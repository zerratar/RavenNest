using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RavenNest.Blazor.Services.Announcements;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     Regenerates the facts that are generated, and checks the ones that are written by hand.
    /// </summary>
    /// <remarks>
    ///     Runs a minute after startup, once the game data is loaded, then every
    ///     <see cref="RefreshInterval"/>, and whenever an administrator presses the button on
    ///     /admin/knowledge. It used to run once: a news post published in the afternoon, a tower
    ///     part reached in the evening or a command the bot gained was not known until the next
    ///     restart.
    ///
    ///     <para>
    ///     Generated facts (from the code, the guides' data, the news, the game's release notes,
    ///     the commands, the how to play page, the site's wiki) are replaced wholesale, source by source. They read what they say from where
    ///     it is decided every time, so they cannot describe a rule that has changed, and one that
    ///     no longer generates is one whose rule or post was removed and which should therefore
    ///     disappear rather than linger. Each source is tried by itself: one that fails leaves its
    ///     old facts and does not stop the others.
    ///     </para>
    ///
    ///     <para>
    ///     Hand written facts cannot be regenerated, because nothing can write their prose. Instead
    ///     each one may declare which code values its wording depends on and what they were at the
    ///     time. Those are read again here and compared. A mismatch marks the fact stale and says
    ///     what changed; it does not rewrite it, because no machine can do that safely, and it does
    ///     not hide it, because a slightly out of date answer still beats nothing while somebody
    ///     gets round to it. Known issues whose time has run out are flagged the same way.
    ///     </para>
    ///
    ///     <para>
    ///     The wiki is the site's own (/wiki), so its facts are made from its pages at every
    ///     refresh like the rest (<see cref="WikiFacts"/>). It used to be Fandom's, fetched once a
    ///     day over the network; that import is gone, and what it brought lives on as the history
    ///     of the site's pages.
    ///     </para>
    ///
    ///     <para>
    ///     The game's release notes are the one thing read over the network, from GitHub
    ///     (<see cref="GameReleaseNotes"/>, once an hour and when the game's version changes).
    ///     They are news like the site's posts and are replaced together with them. When GitHub
    ///     cannot be reached, the notes read before stay, also across a restart: the facts made
    ///     of them are in the store and are handed back as they are.
    ///     </para>
    /// </remarks>
    public class KnowledgeRefresher : IHostedService, IDisposable
    {
        /// <summary>
        ///     Long enough for the game data to have finished loading. The derived facts read from
        ///     it, and a count of zero items would be a fact that is merely wrong.
        /// </summary>
        private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);

        /// <summary>How often everything that is generated on this machine is generated again.</summary>
        public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);

        private readonly FactService facts;
        private readonly WikiService wiki;
        private readonly WikiBlocks wikiBlocks;
        private readonly GameData gameData;
        private readonly AnnouncementService announcements;
        private readonly GameReleaseNotes releaseNotes;
        private readonly TowerManager tower;
        private readonly ILogger<KnowledgeRefresher> logger;

        private readonly SemaphoreSlim running = new SemaphoreSlim(1, 1);

        private Timer timer;

        public KnowledgeRefresher(
            FactService facts,
            WikiService wiki,
            WikiBlocks wikiBlocks,
            GameData gameData,
            AnnouncementService announcements,
            GameReleaseNotes releaseNotes,
            TowerManager tower,
            ILogger<KnowledgeRefresher> logger)
        {
            this.facts = facts;
            this.wiki = wiki;
            this.wikiBlocks = wikiBlocks;
            this.gameData = gameData;
            this.announcements = announcements;
            this.releaseNotes = releaseNotes;
            this.tower = tower;
            this.logger = logger;
        }

        /// <summary>What the last refresh did, for the admin panel. Null until one has run.</summary>
        public KnowledgeRefreshReport LastReport { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            timer = new Timer(state => { var ignored = RefreshAsync(byHand: false); }, null, StartDelay, RefreshInterval);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            timer?.Change(Timeout.Infinite, Timeout.Infinite);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            timer?.Dispose();
            running.Dispose();
        }

        /// <summary>
        ///     Refreshes everything now and says what happened. The button's.
        /// </summary>
        public Task<KnowledgeRefreshReport> RefreshNowAsync()
        {
            return RefreshAsync(byHand: true);
        }

        /// <summary>
        ///     Refreshes everything now because something outside the server said there is news:
        ///     the community bot, when the owner announces a release (<see cref="KnowledgeRefreshGate"/>).
        ///     GitHub is asked for the release list whatever the hour says, as for the button.
        /// </summary>
        /// <remarks>
        ///     Unlike the button it waits for a refresh that is running rather than taking its
        ///     report: that one may have started before the release went up, and the point of
        ///     asking is the release.
        /// </remarks>
        /// <param name="reason">Why, for the log. Written by the caller, so it is cut and kept on one line.</param>
        public Task<KnowledgeRefreshReport> RefreshOnRequestAsync(string reason)
        {
            reason = new string((reason ?? "").Where(x => !char.IsControl(x)).Take(200).ToArray()).Trim();
            logger.LogInformation("A knowledge refresh was asked for through the community fact API" +
                                  (reason.Length > 0 ? ": " + reason : "."));

            return RefreshAsync(byHand: true, wait: true);
        }

        /// <param name="byHand">Somebody asked for it, so the log says what it did.</param>
        /// <param name="wait">Wait for a refresh that is running and then run, rather than returning its report.</param>
        private async Task<KnowledgeRefreshReport> RefreshAsync(bool byHand, bool wait = false)
        {
            // One at a time. A second caller (the timer while the button's run is still going)
            // gets the last report rather than a second run on top of the first.
            if (wait)
            {
                await running.WaitAsync();
            }
            else if (!await running.WaitAsync(0))
            {
                return LastReport ?? new KnowledgeRefreshReport { Problems = { "A refresh is already running." } };
            }

            var report = new KnowledgeRefreshReport { StartedUtc = DateTime.UtcNow };
            var first = LastReport == null;

            try
            {
                // The one thing that is asked over the network, so it is asked before the steps,
                // which do not wait for anything. Null when GitHub has not answered since the start.
                IReadOnlyList<ReleaseNote> releases = null;
                try
                {
                    releases = await releaseNotes.GetAsync(gameData?.Client?.ClientVersion, now: byHand);
                    if (releaseNotes.LastProblem != null)
                    {
                        report.Problems.Add(releaseNotes.LastProblem + " The release notes from before are kept.");
                    }
                }
                catch (Exception exc)
                {
                    report.Problems.Add("Could not read the game's release notes: " + exc.Message + " The ones from before are kept.");
                }

                Step(report, "the code and the guides", () =>
                    report.Derived = facts.ReplaceGenerated(FactSource.Derived,
                        DerivedFacts.Generate(gameData, tower.Revealed()), "the code"));

                Step(report, "the news and the release notes", () =>
                {
                    var news = NewsFacts.Generate(announcements.GetPublished());

                    // Without a list from GitHub (it was down when the server started), the facts
                    // of the release notes in the store are generated again as they are: replacing
                    // the news without them would take them away.
                    var notes = releases != null
                        ? ReleaseNoteFacts.Generate(releases, report.Problems)
                        : facts.GetByStatus(FactStatus.Published)
                            .Where(ReleaseNoteFacts.IsReleaseNote)
                            .OrderBy(x => x.CreatedUtc).ThenBy(x => x.Id)
                            .Select(ReleaseNoteFacts.Again)
                            .ToList();

                    facts.ReplaceGenerated(FactSource.News, news.Concat(notes), "the news");

                    report.News = news.Count;
                    report.ReleaseNotes = notes.Count;
                    report.ReleasesHeldBack = releases != null ? ReleaseNoteFacts.CountHeldBack(releases) : 0;
                });

                Step(report, "the commands", () =>
                {
                    // An empty list means the file was missing or could not be read, not that the
                    // bot has no commands, so what was there before stays.
                    var commands = CommandFacts.Generate(CommandFacts.DefaultPath);
                    if (commands.Count == 0)
                    {
                        report.Problems.Add("commands.json was missing, empty or unreadable. The command facts from before are kept.");
                        return;
                    }

                    report.Commands = facts.ReplaceGenerated(FactSource.Command, commands, "the bot's command list");
                });

                Step(report, "the how to play page", () =>
                    report.Guide = facts.ReplaceGenerated(FactSource.Guide,
                        HowToPlayFacts.Generate(), "the how to play page"));

                Step(report, "the wiki", () =>
                {
                    // What the site's wiki says now, and nothing else: a page that was deleted, or
                    // one waiting for its game version, has no facts, and the Fandom facts of
                    // before go with the first run.
                    var released = gameData?.Client != null ? gameData.GetClientVersion() : new Version();
                    var pages = WikiFacts.Pages(wiki);
                    var generated = WikiFacts.Generate(pages, text => WikiFacts.BlocksAsText(wikiBlocks, text), released, report.Problems);

                    report.Wiki = facts.ReplaceGenerated(FactSource.Wiki, generated, WikiFacts.CreatedBy);
                    report.WikiPagesHeldBack = WikiFacts.CountHeldBack(pages, released);
                });

                Step(report, "the known issues", () => report.KnownIssuesExpired = facts.ExpireKnownIssues());
                Step(report, "the facts that depend on the code", () => report.MarkedStale = CheckDependencies());

                facts.MarkRefreshed();
                report.FinishedUtc = DateTime.UtcNow;
                LastReport = report;

                // The log goes to the database, and this runs all day: a line for the first run,
                // for the button and for anything that went wrong, not one every quarter of an hour.
                if (first || byHand || report.Problems.Count > 0)
                {
                    logger.LogInformation("Knowledge refreshed: " + report.Summary());
                }

                return report;
            }
            catch (Exception exc)
            {
                // A knowledge base that failed to refresh is out of date. One that took the server
                // down with it is worse.
                logger.LogError("Could not refresh the knowledge base: " + exc);
                report.Problems.Add("The refresh stopped: " + exc.Message);
                report.FinishedUtc = DateTime.UtcNow;
                LastReport = report;
                return report;
            }
            finally
            {
                running.Release();
            }
        }

        private void Step(KnowledgeRefreshReport report, string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception exc)
            {
                report.Problems.Add("Could not refresh " + what + ": " + exc.Message);
                logger.LogError("Could not refresh " + what + ": " + exc);
            }
        }

        /// <summary>
        ///     Flags hand written facts whose wording describes a value the code no longer holds.
        /// </summary>
        private int CheckDependencies()
        {
            var stale = 0;

            foreach (var fact in facts.GetByStatus(FactStatus.Published))
            {
                if (fact.DependsOn == null || fact.DependsOn.Count == 0) continue;
                if (fact.IsGenerated) continue;

                foreach (var dependency in fact.DependsOn)
                {
                    var now = CodeValues.Read(dependency.Key);
                    if (now == null || now == dependency.Value) continue;

                    facts.MarkStale(fact.Id,
                        "Written when " + dependency.Key + " was " + dependency.Value +
                        ". It is now " + now + ".");

                    stale++;
                    break;
                }
            }

            if (stale > 0)
            {
                logger.LogWarning(stale + " fact(s) describe something in the code that has since " +
                                  "changed, and are flagged for review.");
            }

            return stale;
        }
    }

    /// <summary>What one refresh did.</summary>
    public class KnowledgeRefreshReport
    {
        public DateTime StartedUtc { get; set; }
        public DateTime? FinishedUtc { get; set; }

        public int Derived { get; set; }
        public int News { get; set; }

        /// <summary>Facts from the game's release notes on GitHub. They are news too, counted apart from the site's posts.</summary>
        public int ReleaseNotes { get; set; }

        /// <summary>Releases that make no facts yet: pre-releases no full release has caught up with.</summary>
        public int ReleasesHeldBack { get; set; }

        public int Commands { get; set; }
        public int Guide { get; set; }

        public int Wiki { get; set; }

        /// <summary>Wiki pages that make no facts yet, because the game version they are about is not out.</summary>
        public int WikiPagesHeldBack { get; set; }

        public int KnownIssuesExpired { get; set; }
        public int MarkedStale { get; set; }

        public List<string> Problems { get; } = new List<string>();

        public string Summary()
        {
            var text = Derived + " from the code and the guides, " + News + " from the news, " + ReleaseNotes +
                       " from the game's release notes, " + Commands +
                       " commands, " + Guide + " from the how to play page, " + Wiki + " from the wiki.";

            if (ReleasesHeldBack > 0) text += " " + ReleasesHeldBack + " pre-release(s) wait for their full release.";

            if (WikiPagesHeldBack > 0) text += " " + WikiPagesHeldBack + " wiki page(s) wait for their game version.";

            if (KnownIssuesExpired > 0) text += " " + KnownIssuesExpired + " known issue(s) ran out.";
            if (MarkedStale > 0) text += " " + MarkedStale + " fact(s) flagged as out of date.";
            if (Problems.Count > 0) text += " Problems: " + string.Join(" ", Problems);

            return text;
        }
    }
}
