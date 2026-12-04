using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     What the assistant knows, and the only thing that writes it.
    /// </summary>
    /// <remarks>
    ///     One JSON file, for the same reasons announcements are: this project has no EF migrations
    ///     and nothing reconciles the schema at startup, so a table is a hand run deployment step,
    ///     and GameData loads every set eagerly so a DbSet without a table takes the server down at
    ///     boot rather than on first use. Facts are also the right shape for a file. There are
    ///     hundreds rather than millions, nothing joins to them, and being able to read the whole
    ///     knowledge base in a text editor is worth a great deal while its shape is still being
    ///     learned.
    ///
    ///     <para>
    ///     Held in memory once read. Writes replace the file through a temporary file and a move, so
    ///     a crash part way through leaves the previous version rather than half of a new one.
    ///     </para>
    ///
    ///     <para>
    ///     A change to what the facts say is written at once. How often a fact was used, and the
    ///     list of questions nothing answered, are written a little later (<see cref="SaveDelay"/>):
    ///     a search is the common case, and rewriting the whole file for every one of them was most
    ///     of what this class did. A server that is killed loses up to that much counting and
    ///     nothing else.
    ///     </para>
    /// </remarks>
    public class FactService : IDisposable
    {
        /// <summary>
        ///     How many facts a search hands back.
        /// </summary>
        /// <remarks>
        ///     Small on purpose. Every returned fact is tokens in the next request, and an
        ///     assistant given twelve loosely related paragraphs writes a worse answer than one
        ///     given three good ones.
        /// </remarks>
        private const int SearchLimit = 5;

        /// <summary>The most a caller may ask for, whatever it sends.</summary>
        public const int MaxSearchLimit = 10;

        /// <summary>
        ///     Below this a fact is not an answer to the question and is not returned.
        /// </summary>
        /// <remarks>
        ///     The score is the share of the question a fact covers (<see cref="Bm25Index{T}"/>).
        ///     A fact that shares one common word with a five word question lands under this, which
        ///     is what keeps "nearest thing" from being handed over as if it were the answer.
        /// </remarks>
        public const double MinimumScore = 0.25;

        /// <summary>
        ///     Below this the best result is a guess, and the question goes on the gaps list even
        ///     though something came back.
        /// </summary>
        /// <remarks>
        ///     The gaps list used to fill only when nothing matched at all, which with a few hundred
        ///     facts is almost never: something always shares a word. So the questions nobody could
        ///     really answer went unrecorded. Now a weak best match counts as not knowing.
        /// </remarks>
        public const double GoodScore = 0.5;

        /// <summary>
        ///     When less than this share of a question's words occurs anywhere in the facts, the
        ///     question goes on the gaps list whatever came back.
        /// </summary>
        /// <remarks>
        ///     "How do I change my outfit" shares "change" with a dozen facts and "outfit" with
        ///     none. The dozen come back, some of them scoring well enough, and not one is about
        ///     outfits. A word the whole knowledge base has never used is the plainest sign there
        ///     is that it does not cover the question.
        /// </remarks>
        public const double KnownWordsForAnAnswer = 0.6;

        /// <summary>How long a use count or a recorded gap may wait before it is written to disk.</summary>
        private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds(30);

        private readonly string FilePath;
        private readonly string MissesPath;

        private readonly ILogger<FactService> logger;
        private readonly object mutex = new object();

        private List<Fact> facts;
        private List<KnowledgeMiss> misses;

        /// <summary>The search index over the retrievable facts. Null whenever the facts have changed since it was built.</summary>
        private Bm25Index<Fact> index;

        private Timer saveTimer;
        private bool factsUnsaved;
        private bool missesUnsaved;

        public FactService(ILogger<FactService> logger)
            : this(logger, FolderPaths.GeneratedDataPath)
        {
        }

        /// <summary>For tests: the same store over a folder of its own.</summary>
        public FactService(ILogger<FactService> logger, string dataFolder)
        {
            this.logger = logger;
            FilePath = Path.Combine(dataFolder, "facts.json");
            MissesPath = Path.Combine(dataFolder, "knowledge-misses.json");
        }

        /// <summary>Everything, for the admin panel.</summary>
        public IReadOnlyList<Fact> GetAll()
        {
            lock (mutex)
            {
                Load();
                return facts.OrderByDescending(x => x.UpdatedUtc ?? x.CreatedUtc).ToList();
            }
        }

        public IReadOnlyList<Fact> GetByStatus(FactStatus status)
        {
            lock (mutex)
            {
                Load();
                return facts.Where(x => x.Status == status)
                    .OrderByDescending(x => x.CreatedUtc)
                    .ToList();
            }
        }

        public Fact Get(Guid id)
        {
            lock (mutex)
            {
                Load();
                return facts.FirstOrDefault(x => x.Id == id);
            }
        }

        // ---- search ----------------------------------------------------------------------------

        /// <summary>
        ///     What the assistant is allowed to find.
        /// </summary>
        /// <remarks>
        ///     Whole words, ranked with BM25 (<see cref="Bm25Index{T}"/>): a word that is rare in the
        ///     knowledge base counts for more than one that is everywhere, the title counts for more
        ///     than the body because a title is written to be the question, and a fact that covers
        ///     too little of the question does not come back at all. Before this it looked for the
        ///     question's words anywhere inside the text, so "pet" found "competition".
        ///
        ///     <para>
        ///     Keyword scoring rather than embeddings, and that is a sizing decision rather than a
        ///     preference: at this corpus size it is as good, and when it returns the wrong thing
        ///     you can see exactly why. The moment the gaps list says otherwise, the shape here
        ///     does not have to change, only the scoring.
        ///     </para>
        /// </remarks>
        public IReadOnlyList<Fact> Search(string query, int limit = SearchLimit)
        {
            return Search(query, new FactSearchOptions { Limit = limit }).Hits.Select(x => x.Fact).ToList();
        }

        /// <summary>
        ///     The same search with its scores, and with a say over what may come back.
        /// </summary>
        /// <remarks>
        ///     Internal facts never come back from here, whoever asks: this is the search the
        ///     assistants use, and an assistant that answers players has no business holding what
        ///     was written for the people who run the game. Spoilers only when asked for.
        ///
        ///     <para>
        ///     Every source ranks by its score alone. Wiki facts used to come after everything
        ///     else, when the wiki was Fandom's; it is the site's own now and kept at the released
        ///     game, so a wiki page that answers the question best comes first.
        ///     </para>
        /// </remarks>
        public FactSearchResult Search(string query, FactSearchOptions options)
        {
            options ??= new FactSearchOptions();
            var limit = Math.Clamp(options.Limit, 1, MaxSearchLimit);

            if (string.IsNullOrWhiteSpace(query)) return FactSearchResult.Nothing;

            lock (mutex)
            {
                Load();

                index ??= new Bm25Index<Fact>(facts.Where(x => x.IsRetrievable), SearchText, x => x.Title,
                    ReleaseNoteFacts.Standing(facts.Where(x => x.IsRetrievable)));

                var hits = index.Search(query, MinimumScore, int.MaxValue)
                    .Where(x => x.Item.Visibility != FactVisibility.Internal)
                    .Where(x => options.IncludeSpoilers || x.Item.Visibility != FactVisibility.Spoiler)
                    .Take(limit)
                    .Select(x => new FactHit(x.Item, Math.Round(x.Score, 3)))
                    .ToList();

                if (hits.Count > 0 && options.CountUse)
                {
                    var now = DateTime.UtcNow;
                    foreach (var hit in hits)
                    {
                        hit.Fact.TimesUsed++;
                        hit.Fact.LastUsedUtc = now;
                    }

                    factsUnsaved = true;
                    SaveSoon();
                }

                var gapRecorded = false;

                if (options.RecordGaps &&
                    (hits.Count == 0 || hits.Max(x => x.Score) < GoodScore || index.KnownShare(query) < KnownWordsForAnAnswer))
                {
                    // The gaps are the backlog. A question nobody could answer is exactly the fact
                    // somebody should write, and this is the only place that knows.
                    RecordMiss(query, options.Origin, null);
                    gapRecorded = true;
                }

                return new FactSearchResult(hits, gapRecorded);
            }
        }

        /// <summary>
        ///     The fact a piece of text most likely means, or null. Looks without leaving a trace:
        ///     nothing is counted as used and nothing lands on the gaps list.
        /// </summary>
        public Fact FindBest(string text)
        {
            return Search(text, new FactSearchOptions { Limit = 1, CountUse = false, RecordGaps = false })
                .Hits.FirstOrDefault()?.Fact;
        }

        /// <summary>
        ///     What a fact is found by. The title three times and the tags twice, which is how
        ///     BM25 is told that a word in the title matters more than the same word in the body.
        /// </summary>
        private static string SearchText(Fact fact)
        {
            var title = fact.Title ?? "";
            var tags = string.Join(" ", fact.Tags ?? new List<string>());
            return title + "\n" + title + "\n" + title + "\n" + tags + "\n" + tags + "\n" + (fact.Body ?? "");
        }

        /// <summary>Questions nothing answered well, newest first. The list of facts worth writing.</summary>
        public IReadOnlyList<KnowledgeMiss> GetMisses()
        {
            lock (mutex)
            {
                LoadMisses();
                return misses.OrderByDescending(x => x.LastAskedUtc).ToList();
            }
        }

        public void ClearMisses()
        {
            lock (mutex)
            {
                misses = new List<KnowledgeMiss>();
                PersistMisses();
            }
        }

        /// <summary>
        ///     Writes down a question that could not be answered, when the search itself did not.
        /// </summary>
        /// <remarks>
        ///     For an assistant that searched, got something back, and still had no answer in it.
        ///     Only it can know that, so it gets to say so.
        /// </remarks>
        public void RecordGap(string question, string origin, string note)
        {
            if (string.IsNullOrWhiteSpace(question)) return;

            lock (mutex)
            {
                RecordMiss(question, origin, note);
            }
        }

        // ---- writing ---------------------------------------------------------------------------

        /// <summary>Creates or replaces a fact and returns what was stored.</summary>
        public Fact Save(Fact fact)
        {
            if (fact == null) throw new ArgumentNullException(nameof(fact));

            lock (mutex)
            {
                Load();

                var now = DateTime.UtcNow;
                if (fact.Id == Guid.Empty)
                {
                    fact.Id = Guid.NewGuid();
                    fact.CreatedUtc = now;
                }
                else
                {
                    fact.UpdatedUtc = now;
                }

                fact.Title = (fact.Title ?? "").Trim();
                fact.Body = (fact.Body ?? "").Trim();

                var existing = facts.FindIndex(x => x.Id == fact.Id);
                if (existing >= 0) facts[existing] = fact;
                else facts.Add(fact);

                Changed();
                return fact;
            }
        }

        /// <summary>
        ///     Takes a fact somebody outside the admin panel suggests, as a proposal.
        /// </summary>
        /// <remarks>
        ///     There is no status parameter, on purpose. Whatever calls this cannot publish: the
        ///     fact waits in the review queue, invisible to every assistant, until an administrator
        ///     accepts it there. The same title and body proposed again is the one already waiting,
        ///     so a caller that retries does not fill the queue with copies.
        /// </remarks>
        public Fact Propose(
            string title, string body, IEnumerable<string> tags,
            FactOrigin origin, string originLabel, string sourceNote, string link, string createdBy)
        {
            title = (title ?? "").Trim();
            body = (body ?? "").Trim();

            lock (mutex)
            {
                Load();

                var waiting = facts.FirstOrDefault(x =>
                    x.Status == FactStatus.Proposed &&
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(x.Body, body, StringComparison.Ordinal));

                if (waiting != null) return waiting;

                var fact = new Fact
                {
                    Id = Guid.NewGuid(),
                    Title = title,
                    Body = body,
                    Tags = (tags ?? Array.Empty<string>()).ToList(),
                    Source = FactSource.Learned,
                    Status = FactStatus.Proposed,
                    Visibility = FactVisibility.Public,
                    Origin = origin,
                    OriginLabel = originLabel,
                    CreatedBy = createdBy,
                    CreatedUtc = DateTime.UtcNow,
                    Context = sourceNote,
                    SourceUrl = link
                };

                facts.Add(fact);
                Changed();
                return fact;
            }
        }

        /// <summary>
        ///     Takes an answer the owner read and posted on Discord as a published fact: the owner's
        ///     Post was the review. The same title and body waiting as a proposal is accepted
        ///     instead, and the same already published is left as it is.
        /// </summary>
        /// <remarks>
        ///     Only the community API's "posted" calls this, for answers checked against the code
        ///     that the owner chose to send to a member; everything else the bot sends is proposed.
        /// </remarks>
        public Fact AddPosted(
            string title, string body, IEnumerable<string> tags,
            string originLabel, string sourceNote, string link, string acceptedBy)
        {
            title = (title ?? "").Trim();
            body = (body ?? "").Trim();

            lock (mutex)
            {
                Load();

                var same = facts.FirstOrDefault(x =>
                    (x.Status == FactStatus.Proposed || x.Status == FactStatus.Published) &&
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(x.Body, body, StringComparison.Ordinal));

                if (same != null && same.Status == FactStatus.Published) return same;

                var now = DateTime.UtcNow;
                var fact = same ?? new Fact
                {
                    Id = Guid.NewGuid(),
                    Title = title,
                    Body = body,
                    Tags = (tags ?? Array.Empty<string>()).ToList(),
                    Source = FactSource.Learned,
                    Visibility = FactVisibility.Public,
                    Origin = FactOrigin.Discord,
                    OriginLabel = originLabel,
                    CreatedBy = "the community bot",
                    CreatedUtc = now,
                    Context = sourceNote,
                    SourceUrl = link
                };

                fact.Status = FactStatus.Published;
                fact.AcceptedBy = acceptedBy;
                fact.AcceptedUtc = now;

                if (same == null) facts.Add(fact);
                Changed();
                return fact;
            }
        }

        /// <summary>How many facts were published from the owner's posts since a time, so a caller gone wrong can be stopped.</summary>
        public int CountPostedSince(DateTime sinceUtc, string acceptedBy)
        {
            lock (mutex)
            {
                Load();
                return facts.Count(x =>
                    x.Origin == FactOrigin.Discord && x.AcceptedUtc >= sinceUtc &&
                    string.Equals(x.AcceptedBy, acceptedBy, StringComparison.Ordinal));
            }
        }

        /// <summary>How many proposals from one origin are waiting, so a caller gone wrong can be stopped.</summary>
        public int CountProposed(FactOrigin origin)
        {
            lock (mutex)
            {
                Load();
                return facts.Count(x => x.Status == FactStatus.Proposed && x.Origin == origin);
            }
        }

        /// <summary>
        ///     Accepts a proposal, so the assistant may use it.
        /// </summary>
        public bool Accept(Guid id, string acceptedBy)
        {
            lock (mutex)
            {
                Load();

                var fact = facts.FirstOrDefault(x => x.Id == id);
                if (fact == null) return false;

                fact.Status = FactStatus.Published;
                fact.AcceptedBy = acceptedBy;
                fact.AcceptedUtc = DateTime.UtcNow;

                // Superseding retires the old one here rather than at proposal time, so nothing is
                // lost while a proposal is still only a proposal.
                if (fact.Supersedes != null)
                {
                    var previous = facts.FirstOrDefault(x => x.Id == fact.Supersedes.Value);
                    if (previous != null) previous.Status = FactStatus.Retired;
                }

                Changed();
                return true;
            }
        }

        /// <summary>
        ///     Takes a fact out of use without losing it.
        /// </summary>
        /// <remarks>
        ///     Retiring rather than deleting, so a wrong answer somebody saw can still be traced to
        ///     what it said. Deleting is available for proposals, which nobody has seen.
        /// </remarks>
        public bool Retire(Guid id)
        {
            lock (mutex)
            {
                Load();
                var fact = facts.FirstOrDefault(x => x.Id == id);
                if (fact == null) return false;

                fact.Status = FactStatus.Retired;
                fact.UpdatedUtc = DateTime.UtcNow;
                Changed();
                return true;
            }
        }

        public bool Delete(Guid id)
        {
            lock (mutex)
            {
                Load();
                var removed = facts.RemoveAll(x => x.Id == id) > 0;
                if (removed) Changed();
                return removed;
            }
        }

        /// <summary>
        ///     Replaces every fact of one generated source with a freshly generated set, and
        ///     returns how many the source has now.
        /// </summary>
        /// <remarks>
        ///     Wholesale rather than merged, because a generated fact that no longer generates is
        ///     one whose rule, page or post was removed, and it should disappear rather than linger
        ///     describing something that is gone. The caller is responsible for not calling this
        ///     with nothing when nothing means the source could not be read: a wiki that is down
        ///     for an afternoon must not empty the knowledge base.
        ///
        ///     <para>
        ///     Each fact's id comes from its source and title (<see cref="FactIds"/>), so the same
        ///     fact has the same id after every refresh and every restart. Before, every restart
        ///     gave every generated fact a new one. A stable id is what lets a use count survive,
        ///     and what lets anything outside (the bot's log, a case file) point at a fact and
        ///     still find it next week. Two facts of one source with the same title get their ids
        ///     in the order they were generated.
        ///     </para>
        /// </remarks>
        public int ReplaceGenerated(FactSource source, IEnumerable<Fact> generated, string createdBy)
        {
            lock (mutex)
            {
                Load();

                var previous = new Dictionary<Guid, Fact>();
                foreach (var old in facts.Where(x => x.Source == source)) previous[old.Id] = old;

                var now = DateTime.UtcNow;
                var taken = new HashSet<Guid>();
                var fresh = new List<Fact>();

                foreach (var fact in generated)
                {
                    if (fact == null || string.IsNullOrWhiteSpace(fact.Title) || string.IsNullOrWhiteSpace(fact.Body)) continue;

                    fact.Title = fact.Title.Trim();
                    fact.Body = fact.Body.Trim();
                    fact.Source = source;
                    fact.Status = FactStatus.Published;
                    fact.Origin = FactOrigin.Site;
                    fact.CreatedBy ??= createdBy;

                    var occurrence = 1;
                    var id = FactIds.For(source, fact.Title, occurrence);
                    while (!taken.Add(id)) id = FactIds.For(source, fact.Title, ++occurrence);
                    fact.Id = id;

                    if (previous.TryGetValue(id, out var before))
                    {
                        fact.CreatedUtc = before.CreatedUtc;
                        fact.TimesUsed = before.TimesUsed;
                        fact.LastUsedUtc = before.LastUsedUtc;
                        fact.UpdatedUtc = before.Body == fact.Body ? before.UpdatedUtc : now;
                    }
                    else
                    {
                        fact.CreatedUtc = now;
                    }

                    fresh.Add(fact);
                }

                // Most refreshes find nothing new. Then nothing is written and the search index
                // stays as it is, so refreshing often costs nothing.
                if (fresh.Count == previous.Count && fresh.All(x => previous.TryGetValue(x.Id, out var before) && SameFact(before, x)))
                {
                    return fresh.Count;
                }

                facts.RemoveAll(x => x.Source == source);
                facts.AddRange(fresh);

                Changed();
                return fresh.Count;
            }
        }

        /// <summary>Whether a regenerated fact says what the one before it said.</summary>
        private static bool SameFact(Fact a, Fact b)
        {
            return a.Title == b.Title &&
                   a.Body == b.Body &&
                   a.SourceUrl == b.SourceUrl &&
                   a.Version == b.Version &&
                   a.Visibility == b.Visibility &&
                   a.Status == b.Status &&
                   (a.Tags ?? new List<string>()).SequenceEqual(b.Tags ?? new List<string>());
        }

        /// <summary>Replaces every fact generated from the code. See <see cref="ReplaceGenerated"/>.</summary>
        public void ReplaceDerived(IEnumerable<Fact> generated)
        {
            ReplaceGenerated(FactSource.Derived, generated, "the code");
        }

        /// <summary>Replaces every fact from the site's wiki. See <see cref="ReplaceGenerated"/>.</summary>
        public void ReplaceFromWiki(IEnumerable<Fact> generated)
        {
            ReplaceGenerated(FactSource.Wiki, generated, WikiFacts.CreatedBy);
        }

        /// <summary>
        ///     Flags the known issues whose time has run out, and returns how many.
        /// </summary>
        /// <remarks>
        ///     A known issue is written when something breaks and forgotten when it is fixed. Past
        ///     its end it stops being presented as a current problem and lands in the out of date
        ///     list, where somebody either gives it more time or retires it.
        /// </remarks>
        public int ExpireKnownIssues()
        {
            lock (mutex)
            {
                Load();

                var now = DateTime.UtcNow;
                var expired = 0;

                foreach (var fact in facts)
                {
                    if (fact.Status != FactStatus.Published) continue;
                    if (!fact.KnownIssue || fact.KnownIssueUntilUtc == null || fact.KnownIssueUntilUtc > now) continue;

                    fact.Status = FactStatus.Stale;
                    fact.Context = "A known issue that was expected to be fixed by " +
                                   fact.KnownIssueUntilUtc.Value.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) +
                                   ". Check whether it still happens.";
                    fact.UpdatedUtc = now;
                    expired++;
                }

                if (expired > 0) Changed();
                return expired;
            }
        }

        /// <summary>
        ///     Marks a fact as describing something the code no longer says.
        /// </summary>
        public bool MarkStale(Guid id, string what)
        {
            lock (mutex)
            {
                Load();
                var fact = facts.FirstOrDefault(x => x.Id == id);
                if (fact == null || fact.Status != FactStatus.Published) return false;

                fact.Status = FactStatus.Stale;
                fact.Context = what;
                fact.UpdatedUtc = DateTime.UtcNow;
                Changed();
                return true;
            }
        }

        // ---- numbers ---------------------------------------------------------------------------

        /// <summary>What the store holds, in numbers.</summary>
        public FactCounts GetCounts()
        {
            lock (mutex)
            {
                Load();
                LoadMisses();

                var counts = new FactCounts
                {
                    Total = facts.Count,
                    Published = facts.Count(x => x.Status == FactStatus.Published),
                    Proposed = facts.Count(x => x.Status == FactStatus.Proposed),
                    Stale = facts.Count(x => x.Status == FactStatus.Stale),
                    Retired = facts.Count(x => x.Status == FactStatus.Retired),
                    Gaps = misses.Count,
                    LastRefreshUtc = LastRefreshUtc
                };

                foreach (var group in facts.Where(x => x.Status == FactStatus.Published).GroupBy(x => x.Source))
                {
                    counts.PublishedBySource[group.Key.ToString()] = group.Count();
                }

                return counts;
            }
        }

        /// <summary>When the generated facts were last rebuilt. Null until the first refresh has run.</summary>
        public DateTime? LastRefreshUtc { get; private set; }

        public void MarkRefreshed()
        {
            LastRefreshUtc = DateTime.UtcNow;
        }

        // ---- storage ---------------------------------------------------------------------------

        /// <summary>The facts changed: write them now, and build the search index again at the next search.</summary>
        private void Changed()
        {
            index = null;
            Persist();
        }

        /// <summary>
        ///     Writes what is waiting to be written, now. Called when the server stops, and by tests.
        /// </summary>
        public void Flush()
        {
            lock (mutex)
            {
                if (factsUnsaved && facts != null) Persist();
                if (missesUnsaved && misses != null) PersistMisses();
            }
        }

        public void Dispose()
        {
            Flush();

            lock (mutex)
            {
                saveTimer?.Dispose();
                saveTimer = null;
            }
        }

        /// <summary>Has what is waiting written once, <see cref="SaveDelay"/> from now, however much more arrives meanwhile.</summary>
        private void SaveSoon()
        {
            if (saveTimer != null) return;

            saveTimer = new Timer(_ =>
            {
                lock (mutex)
                {
                    saveTimer?.Dispose();
                    saveTimer = null;
                }

                Flush();
            }, null, SaveDelay, Timeout.InfiniteTimeSpan);
        }

        private void Load()
        {
            if (facts != null) return;

            facts = new List<Fact>();

            try
            {
                if (!File.Exists(FilePath)) return;

                var json = File.ReadAllText(FilePath);
                var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Fact>>(json);
                if (loaded != null) facts = loaded;
            }
            catch (Exception exc)
            {
                // An unreadable file must not take the site down, and nothing overwrites it until
                // somebody saves, so a bad file can still be recovered by hand.
                logger?.LogError("Could not read facts from '" + FilePath + "': " + exc);
            }
        }

        private void Persist()
        {
            factsUnsaved = false;

            try
            {
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(facts, Newtonsoft.Json.Formatting.Indented);
                WriteFile(FilePath, json);
            }
            catch (Exception exc)
            {
                logger?.LogError("Could not write facts to '" + FilePath + "': " + exc);
            }
        }

        /// <summary>
        ///     Through a temporary file and a move, so a crash part way through leaves the previous
        ///     version rather than half of a new one.
        /// </summary>
        private static void WriteFile(string path, string text)
        {
            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            var temp = path + ".tmp";
            File.WriteAllText(temp, text);
            File.Move(temp, path, true);
        }

        // ---- gaps ------------------------------------------------------------------------------

        private void RecordMiss(string query, string origin, string note)
        {
            LoadMisses();

            var text = query.Trim();
            var existing = misses.FirstOrDefault(x =>
                string.Equals(x.Query, text, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.Times++;
                existing.LastAskedUtc = DateTime.UtcNow;
                if (!string.IsNullOrWhiteSpace(origin)) existing.Origin = origin;
                if (!string.IsNullOrWhiteSpace(note)) existing.Note = note;
            }
            else
            {
                misses.Add(new KnowledgeMiss
                {
                    Query = text,
                    Times = 1,
                    LastAskedUtc = DateTime.UtcNow,
                    Origin = string.IsNullOrWhiteSpace(origin) ? null : origin,
                    Note = string.IsNullOrWhiteSpace(note) ? null : note
                });
            }

            missesUnsaved = true;
            SaveSoon();
        }

        private void LoadMisses()
        {
            if (misses != null) return;

            misses = new List<KnowledgeMiss>();

            try
            {
                if (!File.Exists(MissesPath)) return;
                var json = File.ReadAllText(MissesPath);
                var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<List<KnowledgeMiss>>(json);
                if (loaded != null) misses = loaded;
            }
            catch (Exception exc)
            {
                logger?.LogError("Could not read knowledge misses: " + exc);
            }
        }

        private void PersistMisses()
        {
            missesUnsaved = false;

            try
            {
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(misses, Newtonsoft.Json.Formatting.Indented);
                WriteFile(MissesPath, json);
            }
            catch (Exception exc)
            {
                logger?.LogError("Could not write knowledge misses: " + exc);
            }
        }
    }

    /// <summary>
    ///     A question the knowledge base could not answer.
    /// </summary>
    /// <remarks>
    ///     This is the backlog, and it is the only honest source of one. What people actually ask
    ///     and get nothing for beats anybody's guess about what should be written down, and it is
    ///     also the evidence that decides whether keyword retrieval ever needs replacing.
    /// </remarks>
    public class KnowledgeMiss
    {
        public string Query { get; set; }
        public int Times { get; set; }
        public DateTime LastAskedUtc { get; set; }

        /// <summary>Where it was last asked ("discord"), or null for the site's own assistant.</summary>
        public string Origin { get; set; }

        /// <summary>What the assistant that gave up said about it, when it said anything.</summary>
        public string Note { get; set; }
    }

    /// <summary>What a search may return.</summary>
    public class FactSearchOptions
    {
        public int Limit { get; set; } = 5;

        /// <summary>Whether facts marked as spoilers may come back.</summary>
        public bool IncludeSpoilers { get; set; }

        /// <summary>Whether a search that finds nothing useful is written to the gaps list.</summary>
        public bool RecordGaps { get; set; } = true;

        /// <summary>Whether what comes back is counted as used.</summary>
        public bool CountUse { get; set; } = true;

        /// <summary>Who is asking ("discord"), kept with a recorded gap.</summary>
        public string Origin { get; set; }
    }

    public sealed class FactHit
    {
        public FactHit(Fact fact, double score)
        {
            Fact = fact;
            Score = score;
        }

        public Fact Fact { get; }

        /// <summary>0 to 1: how much of the question this fact covers.</summary>
        public double Score { get; }
    }

    public sealed class FactSearchResult
    {
        public static readonly FactSearchResult Nothing = new FactSearchResult(Array.Empty<FactHit>(), false);

        public FactSearchResult(IReadOnlyList<FactHit> hits, bool gapRecorded)
        {
            Hits = hits;
            GapRecorded = gapRecorded;
        }

        public IReadOnlyList<FactHit> Hits { get; }

        /// <summary>Whether this search was written to the gaps list.</summary>
        public bool GapRecorded { get; }
    }

    /// <summary>
    ///     The id of a generated fact: the same for the same source and title, on every server and
    ///     after every restart.
    /// </summary>
    public static class FactIds
    {
        /// <param name="occurrence">1 for the first fact with this title in its source, 2 for the next.</param>
        public static Guid For(FactSource source, string title, int occurrence = 1)
        {
            var words = (title ?? "").Trim().ToLowerInvariant()
                .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            var key = "ravenfall-fact|" + source + "|" + string.Join(" ", words) +
                      (occurrence > 1 ? "|" + occurrence : "");

            // A name based id. MD5 because its 16 bytes are exactly a Guid; nothing here is secret.
            var hash = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(key));
            return new Guid(hash);
        }
    }

    public sealed class FactCounts
    {
        public int Total { get; set; }
        public int Published { get; set; }
        public int Proposed { get; set; }
        public int Stale { get; set; }
        public int Retired { get; set; }
        public int Gaps { get; set; }
        public DateTime? LastRefreshUtc { get; set; }
        public Dictionary<string, int> PublishedBySource { get; } = new Dictionary<string, int>();
    }
}
