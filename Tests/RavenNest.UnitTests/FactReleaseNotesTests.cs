using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Blazor.Services.Knowledge;

namespace RavenNest.UnitTests
{
    /// <summary>
    ///     The game's release notes on GitHub as news facts: what a release makes, which releases
    ///     count as out, and what happens when GitHub does not answer.
    /// </summary>
    [TestClass]
    public class FactReleaseNotesTests
    {
        private string folder;

        [TestInitialize]
        public void Init()
        {
            folder = Path.Combine(Path.GetTempPath(), "ravennest-fact-tests", Guid.NewGuid().ToString("N"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            try { Directory.Delete(folder, true); } catch { }
        }

        private FactService Store() => new FactService(null, folder);

        private static readonly FactSearchOptions Quiet = new FactSearchOptions { RecordGaps = false, CountUse = false };

        private static ReleaseNote Release(string tag, string name, string body, string published = "2026-12-02", bool prerelease = false, bool draft = false)
        {
            return new ReleaseNote
            {
                Tag = tag,
                Name = name,
                Body = body,
                PublishedUtc = DateTime.SpecifyKind(DateTime.Parse(published, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc),
                Prerelease = prerelease,
                Draft = draft
            };
        }

        private const string Notes098 =
            "# Ravenfall v0.9.8.0a Release\r\n\r\n" +
            "Gates and breaks out of the tower, three new tower floors and dual wielding. Compared with v0.9.7.0a.\r\n\r\n" +
            "## Gates (dungeons, reworked)\r\n\r\n" +
            "- **Dungeons are now gates**: rifts from the tower floors your stream has reached.\r\n" +
            "- **Ranks E to S** by the gate's level.\r\n\r\n" +
            "## Dual wielding\r\n\r\n" +
            "Two one-handed weapons at once, from Attack 50.\r\n\r\n" +
            "---\r\n\r\n" +
            "## 💬 Feedback\r\n\r\nYour feedback is always welcome.\r\n\r\n" +
            "## 📺 Ready to Stream Ravenfall?\r\n- [Streamer Setup Guide](https://example.org/setup)\r\n\r\n" +
            "## 💖 Support Ravenfall\r\n- [Become a Patron!](https://example.org/patreon)\r\n\r\n" +
            "## 👾 Join Our Discord\r\n- [Discord](https://example.org/discord)\r\n";

        private const string Notes0961 =
            "# Ravenfall v0.9.6.1a Release\n\n" +
            "**Fixes from the first days of 0.9.6 and a quest tracker for the stream.**\n\n" +
            "## What is new?\n\n" +
            "### Quest tracker\n- A panel on the stream shows the quests of the players around.\n\n" +
            "### Mangoes\n- Mangoes grow on the banana island.\n\n" +
            "## Fixed\n\n- `!raid join` works again.\n";

        // ---- what a release makes ----------------------------------------------------------------

        [TestMethod]
        public void ARelease_MakesAFactOfWhatIsNew_AndOneForEveryHeading()
        {
            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.9.8.0a-alpha", "Ravenfall v0.9.8.0a Release", Notes098) });

            CollectionAssert.AreEqual(new[]
            {
                "What is new in Ravenfall 0.9.8 (release notes v0.9.8.0a)",
                "Gates (dungeons, reworked) (Ravenfall 0.9.8 release notes)",
                "Dual wielding (Ravenfall 0.9.8 release notes)"
            }, facts.Select(x => x.Title).ToArray());

            var first = facts[0];
            StringAssert.Contains(first.Body, "Ravenfall v0.9.8.0a was released on 2 December 2026.");
            StringAssert.Contains(first.Body, "Gates and breaks out of the tower");
            StringAssert.Contains(first.Body, "The notes cover: Gates (dungeons, reworked); Dual wielding.");
            Assert.IsFalse(first.Body.Contains("# Ravenfall"), "The notes' own title is not text.");

            foreach (var fact in facts)
            {
                Assert.AreEqual(FactSource.News, fact.Source);
                Assert.AreEqual("0.9.8.0a", fact.Version);
                Assert.AreEqual("https://github.com/zerratar/Ravenfall-Legacy/releases/tag/v0.9.8.0a-alpha", fact.SourceUrl);
                CollectionAssert.IsSubsetOf(new[] { "news", "release notes", "0.9.8", "v0.9.8", "0.9.8.0a" }, fact.Tags);
                Assert.IsTrue(ReleaseNoteFacts.IsReleaseNote(fact));
            }

            StringAssert.Contains(facts[1].Body, "Dungeons are now gates");
            StringAssert.Contains(facts[1].Body, "(From the release notes of Ravenfall v0.9.8.0a, released 2 December 2026.)");
            Assert.IsFalse(facts[2].Body.Contains("---"), "A rule between parts is no text.");
        }

        [TestMethod]
        public void TheClosingPartsEveryReleaseRepeats_MakeNoFacts()
        {
            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.9.8.0a-alpha", "Ravenfall v0.9.8.0a Release", Notes098) });

            Assert.IsFalse(facts.Any(x => x.Title.Contains("Feedback") || x.Title.Contains("Discord") ||
                                          x.Title.Contains("Support") || x.Title.Contains("Ready to Stream")));
            Assert.IsFalse(facts.Any(x => x.Body.Contains("example.org")));
            Assert.IsFalse(facts[0].Body.Contains("Feedback"), "Nor are they named in what the notes cover.");
        }

        [TestMethod]
        public void AHeadingUnderAnother_IsNamedWithIt()
        {
            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.9.6.1a-alpha", "Ravenfall v0.9.6.1a Release", Notes0961, "2026-11-05") });

            CollectionAssert.AreEqual(new[]
            {
                "What is new in Ravenfall 0.9.6.1 (release notes v0.9.6.1a)",
                "What is new?: Quest tracker (Ravenfall 0.9.6.1 release notes)",
                "What is new?: Mangoes (Ravenfall 0.9.6.1 release notes)",
                "Fixed (Ravenfall 0.9.6.1 release notes)"
            }, facts.Select(x => x.Title).ToArray());

            StringAssert.Contains(facts[0].Body, "The notes cover: What is new?; Fixed.");
            CollectionAssert.Contains(facts[1].Tags, "0.9.6", "A patch is found by the version it patches.");
            CollectionAssert.Contains(facts[1].Tags, "0.9.6.1");
        }

        [TestMethod]
        public void ATagWithoutItsLetter_TakesTheVersionFromTheTitle()
        {
            // The real tag of 0.9.8: "v0.9.8.0-alpha", where every other release has "0a-alpha".
            var release = Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", Notes098);

            Assert.AreEqual(new Version(0, 9, 8, 0), ReleaseNoteFacts.VersionOf(release));
            Assert.AreEqual("0.9.8.0a", ReleaseNoteFacts.FullVersion(release));
            Assert.AreEqual("0.9.8", ReleaseNoteFacts.ShortVersion(release));

            var fact = ReleaseNoteFacts.Generate(new[] { release })[0];
            Assert.AreEqual("0.9.8.0a", fact.Version);
            Assert.AreEqual("https://github.com/zerratar/Ravenfall-Legacy/releases/tag/v0.9.8.0-alpha", fact.SourceUrl);
        }

        [TestMethod]
        public void ATitleThatSaysMore_OpensTheNotes_AndAHashInCodeIsNoHeading()
        {
            var body = "# Ravenfall v0.8.8.5a: New Exp Table!\n\nHello!\n\n## What's New:\n\n```\n# not a heading\n```\n1. A new experience table.\n";
            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.8.8.5a-alpha", "Ravenfall v0.8.8.5a Alpha Release", body, "2023-07-16") });

            Assert.AreEqual(2, facts.Count);
            StringAssert.Contains(facts[0].Body, "New Exp Table!");
            Assert.AreEqual("What's New (Ravenfall 0.8.8.5 release notes)", facts[1].Title);
            StringAssert.Contains(facts[1].Body, "# not a heading");
        }

        [TestMethod]
        public void ALongPart_ContinuesInParts()
        {
            var lines = string.Join("\n", Enumerable.Range(1, 120).Select(i => "- Fixed thing number " + i + " that went wrong in a fight somewhere."));
            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.9.7.0a-alpha", "Ravenfall v0.9.7.0a Release", "Big.\n\n## Fixes\n\n" + lines) });

            var fixes = facts.Where(x => x.Title.StartsWith("Fixes")).ToList();
            Assert.IsTrue(fixes.Count > 1);
            Assert.AreEqual("Fixes (Ravenfall 0.9.7 release notes)", fixes[0].Title);
            Assert.AreEqual("Fixes (part 2) (Ravenfall 0.9.7 release notes)", fixes[1].Title);
            Assert.IsTrue(fixes.All(x => x.Body.Length <= WikiFacts.MaxBody + 200));
            Assert.IsTrue(fixes.All(x => x.Body.Contains("(From the release notes of Ravenfall v0.9.7.0a")));
        }

        [TestMethod]
        public void OlderNotes_WithTheirTitleAsASmallHeading_AndPromotionBetweenTheParts()
        {
            // The shape of the notes of 2023.
            var body = "### A new alpha release of Ravenfall!\n\nA tiny hotfix for Villages and TicTacToe not working as expected\n\n" +
                       "### Want to stream Ravenfall on Twitch?\nCheck out this setup guide: [guide](https://wiki.example.org/index.php/Streamer_Setup_Guide)\n\n" +
                       "### Want to support the development of Ravenfall?\nBecome a Patron at [https://www.patreon.com/ravenfall](https://www.patreon.com/ravenfall) for some benefits!\n\n" +
                       "### Changelog\n- Villages work again.\n\n" +
                       "### Find your crew!\n[Join us](https://discord.gg/abcdef) on our shared journey.\n";

            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.8.7.4a-alpha", "Ravenfall v0.8.7.4a Alpha Release", body, "2023-03-18") });

            CollectionAssert.AreEqual(new[]
            {
                "What is new in Ravenfall 0.8.7.4 (release notes v0.8.7.4a)",
                "Changelog (Ravenfall 0.8.7.4 release notes)"
            }, facts.Select(x => x.Title).ToArray());

            StringAssert.Contains(facts[0].Body, "**A new alpha release of Ravenfall!**");
            StringAssert.Contains(facts[0].Body, "A tiny hotfix for Villages");
            StringAssert.Contains(facts[0].Body, "The notes cover: Changelog.");
            Assert.IsFalse(facts.Any(x => x.Body.Contains("patreon") || x.Body.Contains("discord.gg") || x.Body.Contains("Setup_Guide")));
        }

        [TestMethod]
        public void APartThatSaysSomething_StaysAlthoughItLinksToPatreon()
        {
            var perks = string.Join("\n", Enumerable.Range(1, 12).Select(i => "- Tier " + i + " now gives " + (i * 5) + "% more experience and a larger stash."));
            var body = "Notes.\n\n## Patreon perks raised\n\nSee [Patreon](https://www.patreon.com/ravenfall).\n\n" + perks + "\n";

            var facts = ReleaseNoteFacts.Generate(new[] { Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", body) });

            Assert.IsTrue(facts.Any(x => x.Title.StartsWith("Patreon perks raised")));
        }

        [TestMethod]
        public void APartCarriedOverFromAnEarlierRelease_IsAFactOnlyWhereItFirstStood()
        {
            var issues = "## Known Issues\n\n- The ferry sometimes leaves without its captain, and players who were on it have to rejoin the stream to get back on.\n";
            var releases = new[]
            {
                Release("v0.7.8.3a-alpha", "Ravenfall v0.7.8.3a Alpha Release", "Third.\n\n## Changelog\n\n- Three.\n\n" + issues, "2022-10-03"),
                Release("v0.7.8.2a-alpha", "Ravenfall v0.7.8.2a Alpha Release", "Second.\n\n## Changelog\n\n- Two.\n\n" + issues, "2022-10-02"),
            };

            var facts = ReleaseNoteFacts.Generate(releases);
            var known = facts.Where(x => x.Title.StartsWith("Known Issues")).ToList();

            Assert.AreEqual(1, known.Count);
            Assert.AreEqual("0.7.8.2a", known[0].Version);
            Assert.AreEqual(2, facts.Count(x => x.Title.StartsWith("Changelog")), "Short parts and parts that differ are every release's own.");
            Assert.IsFalse(facts.First(x => x.Version == "0.7.8.3a").Body.Contains("Known Issues"));
        }

        // ---- what is out -------------------------------------------------------------------------

        [TestMethod]
        public void ADraft_AndAPreReleaseAheadOfEveryFullRelease_MakeNoFacts()
        {
            var releases = new[]
            {
                Release("v0.9.9.0a-alpha", "Ravenfall v0.9.9.0a Release", "## Secret\n\nNot out yet.", "2026-12-20", prerelease: true),
                Release("v0.9.8.1a-alpha", "Ravenfall v0.9.8.1a Release", "## Draft\n\nNot published.", "2026-12-10", draft: true),
                Release("v0.9.8.0a-alpha", "Ravenfall v0.9.8.0a Release", Notes098),
                Release("v0.9.3.0a-alpha", "Ravenfall v0.9.3.0a Alpha Release", "## Old test build\n\nWas for testing.", "2025-01-13", prerelease: true),
            };

            var facts = ReleaseNoteFacts.Generate(releases);

            Assert.IsFalse(facts.Any(x => x.Body.Contains("Not out yet") || x.Body.Contains("Not published")));
            Assert.IsFalse(facts.Any(x => x.Version == "0.9.9.0a" || x.Version == "0.9.8.1a"));
            Assert.IsTrue(facts.Any(x => x.Version == "0.9.3.0a"), "A pre-release a full release has passed is history.");
            Assert.AreEqual(1, ReleaseNoteFacts.CountHeldBack(releases), "The draft is not counted: it is not a release yet.");

            // The full release comes: nothing waits any more.
            releases[0].Prerelease = false;
            Assert.IsTrue(ReleaseNoteFacts.Generate(releases).Any(x => x.Version == "0.9.9.0a"));
            Assert.AreEqual(0, ReleaseNoteFacts.CountHeldBack(releases));
        }

        [TestMethod]
        public void EveryReleaseButTheNewest_SaysLaterVersionsMayHaveChangedIt()
        {
            var facts = ReleaseNoteFacts.Generate(new[]
            {
                Release("v0.9.6.1a-alpha", "Ravenfall v0.9.6.1a Release", Notes0961, "2026-11-05"),
                Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", Notes098),
            });

            var newest = facts.Where(x => x.Version == "0.9.8.0a").ToList();
            var older = facts.Where(x => x.Version == "0.9.6.1a").ToList();

            Assert.IsTrue(newest.Count > 0 && older.Count > 0);
            Assert.AreEqual("0.9.8.0a", facts[0].Version, "Newest first.");
            Assert.IsTrue(newest.All(x => !x.Body.Contains("ater versions may have changed")));
            Assert.IsTrue(older.All(x => x.Body.Contains("ater versions may have changed")));
        }

        // ---- in the store ------------------------------------------------------------------------

        [TestMethod]
        public void WhatIsNewInAVersion_FindsThatRelease()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Wiki, new[]
            {
                new Fact { Title = "Dungeons", Body = "Dungeons are gates: rifts from the tower floors. New players start with rank E gates.", SourceUrl = "https://www.ravenfall.stream/wiki/Dungeons" }
            }, "the wiki");
            store.ReplaceGenerated(FactSource.News, ReleaseNoteFacts.Generate(new[]
            {
                Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", Notes098),
                Release("v0.9.6.1a-alpha", "Ravenfall v0.9.6.1a Release", Notes0961, "2026-11-05"),
            }), "the news");

            foreach (var question in new[] { "What's new in 0.9.8?", "what is new in v0.9.8", "0.9.8", "what changed in 0.9.8.0a" })
            {
                var result = store.Search(question, new FactSearchOptions { CountUse = false });
                Assert.IsTrue(result.Hits.Count > 0, question);
                Assert.AreEqual("0.9.8.0a", result.Hits[0].Fact.Version, question);
                Assert.IsFalse(result.GapRecorded, question);
            }

            Assert.AreEqual("What is new in Ravenfall 0.9.8 (release notes v0.9.8.0a)", store.Search("What's new in 0.9.8?", Quiet).Hits[0].Fact.Title);
            Assert.AreEqual("0.9.6.1a", store.Search("what is new in 0.9.6", Quiet).Hits[0].Fact.Version);
        }

        [TestMethod]
        public void AQuestionThatNamesNoVersion_IsAboutTheNewestRelease()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.News, ReleaseNoteFacts.Generate(new[]
            {
                Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", Notes098),
                Release("v0.9.6.1a-alpha", "Ravenfall v0.9.6.1a Release", Notes0961, "2026-11-05"),
                Release("v0.9.6.0a-alpha", "Ravenfall v0.9.6.0a Alpha Release", "New things!\n\n## What is new?\n\nNew quests, a new boat and what changed in the last update.", "2026-11-04"),
                Release("v0.7.7.0a-alpha", "Ravenfall v0.7.7.0a Alpha Release", "### A new alpha release of Ravenfall!\n\nNew new new: the latest update.\n\n### New in version 0.7.7.0a\n\n- New things.", "2022-09-01"),
            }), "the news");

            foreach (var question in new[] { "what's new?", "whats new in the game", "what changed in the last update", "what is in the latest update", "patch notes" })
            {
                var hits = store.Search(question, Quiet).Hits;
                Assert.IsTrue(hits.Count > 0, question);
                Assert.AreEqual("What is new in Ravenfall 0.9.8 (release notes v0.9.8.0a)", hits[0].Fact.Title, question);
            }
        }

        [TestMethod]
        public void OldReleaseNotes_StandBehindWhatElseAnswersAsWell_ButAreStillFound()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Wiki, new[]
            {
                new Fact { Title = "Ferry", Body = "The ferry sails between the islands. A ferry scroll makes the ferry faster for a while.", SourceUrl = "https://www.ravenfall.stream/wiki/Ferry" }
            }, "the wiki");
            store.ReplaceGenerated(FactSource.News, ReleaseNoteFacts.Generate(new[]
            {
                Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", Notes098),
                Release("v0.9.4.0a-alpha", "Ravenfall v0.9.4.0a Alpha Release", "Big.\n\n## Ferry\n\nThe ferry has a ferry scroll now: the ferry sails five times faster.", "2025-05-16"),
            }), "the news");

            var hits = store.Search("ferry", Quiet).Hits;

            Assert.AreEqual(FactSource.Wiki, hits[0].Fact.Source, "How the game is now comes before what was said about it then.");
            Assert.IsTrue(hits.Any(x => x.Fact.Version == "0.9.4.0a"));
            Assert.AreEqual(hits[0].Score, hits.First(x => x.Fact.Version == "0.9.4.0a").Score, "The score a caller sees is not lowered.");

            var standing = ReleaseNoteFacts.Standing(store.GetByStatus(FactStatus.Published));
            Assert.AreEqual(1.0, standing(hits[0].Fact));
            Assert.AreEqual(1.0, standing(store.Search("dual wielding", Quiet).Hits[0].Fact), "The newest release stands like any fact.");
            Assert.IsTrue(standing(hits.First(x => x.Fact.Version == "0.9.4.0a").Fact) < 1);
        }

        [TestMethod]
        public void WithoutAnAnswerFromGitHub_TheStoredFactsAreGeneratedAgainAsTheyAre()
        {
            var store = Store();
            var site = new Fact { Title = "A post", Body = "On the site.", SourceUrl = "https://www.ravenfall.stream/news/a-post" };
            var notes = ReleaseNoteFacts.Generate(new[] { Release("v0.9.8.0-alpha", "Ravenfall v0.9.8.0a Release", Notes098) });
            store.ReplaceGenerated(FactSource.News, new[] { site }.Concat(notes), "the news");

            var before = store.GetByStatus(FactStatus.Published).ToDictionary(x => x.Id, x => x.Body);

            // What the refresh does when it has no list: the site's news anew, the notes from the store.
            var kept = store.GetByStatus(FactStatus.Published).Where(ReleaseNoteFacts.IsReleaseNote).Select(ReleaseNoteFacts.Again).ToList();
            Assert.AreEqual(notes.Count, kept.Count, "The site's post is not taken for a release note.");

            var again = new Fact { Title = "A post", Body = "On the site.", SourceUrl = "https://www.ravenfall.stream/news/a-post" };
            store.ReplaceGenerated(FactSource.News, new[] { again }.Concat(kept), "the news");

            var after = store.GetByStatus(FactStatus.Published).ToDictionary(x => x.Id, x => x.Body);
            CollectionAssert.AreEquivalent(before.Keys.ToList(), after.Keys.ToList());
            Assert.IsTrue(before.All(x => after[x.Key] == x.Value));
            Assert.AreEqual("0.9.8.0a", store.Search("dual wielding", Quiet).Hits[0].Fact.Version);
        }

        // ---- asking GitHub -----------------------------------------------------------------------

        private const string ListJson =
            "[{\"tag_name\":\"v0.9.8.0-alpha\",\"name\":\"Ravenfall v0.9.8.0a Release\",\"draft\":false,\"prerelease\":false," +
            "\"published_at\":\"2026-12-02T16:07:59Z\",\"body\":\"Notes.\\r\\n\\r\\n## Gates\\r\\n\\r\\nRifts.\",\"html_url\":\"https://example.org/elsewhere\"}," +
            "{\"tag_name\":\"v0.9.3.0a-alpha\",\"name\":null,\"draft\":false,\"prerelease\":true,\"published_at\":\"2025-01-13T16:44:12Z\",\"body\":null}," +
            "{\"name\":\"no tag\"}, 7]";

        private sealed class FakeGitHub
        {
            public readonly List<HttpRequestMessage> Requests = new List<HttpRequestMessage>();
            public Func<HttpRequestMessage, HttpResponseMessage> Answer;

            public Task<HttpResponseMessage> Send(HttpRequestMessage request)
            {
                Requests.Add(request);
                return Task.FromResult(Answer(request));
            }

            public static HttpResponseMessage Ok(string json, string etag = "\"one\"")
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
                if (etag != null) response.Headers.TryAddWithoutValidation("ETag", etag);
                return response;
            }
        }

        [TestMethod]
        public void TheList_IsReadAsGitHubSendsIt()
        {
            var list = GameReleaseNotes.Parse(ListJson);

            Assert.AreEqual(2, list.Count, "An entry without a tag, or that is no release at all, is passed over.");
            Assert.AreEqual("v0.9.8.0-alpha", list[0].Tag);
            Assert.AreEqual(new DateTime(2026, 12, 2, 16, 7, 59, DateTimeKind.Utc), list[0].PublishedUtc);
            Assert.IsFalse(list[0].Prerelease);
            Assert.IsTrue(list[1].Prerelease);
            Assert.AreEqual("", list[1].Body);

            var fact = ReleaseNoteFacts.Generate(list).First(x => x.Title.StartsWith("Gates"));
            Assert.AreEqual("https://github.com/zerratar/Ravenfall-Legacy/releases/tag/v0.9.8.0-alpha", fact.SourceUrl,
                "The link is made from the tag, not taken from the answer.");
        }

        [TestMethod]
        public void SomethingThatIsNoList_IsAProblem_NotAnEmptyList()
        {
            foreach (var answer in new[] { "{\"message\":\"API rate limit exceeded\"}", "<html>", "", null })
            {
                try
                {
                    GameReleaseNotes.Parse(answer);
                    Assert.Fail("Expected a problem for: " + answer);
                }
                catch (AssertFailedException) { throw; }
                catch (Exception exc)
                {
                    StringAssert.Contains(exc.Message, "not a list of releases");
                }
            }
        }

        [TestMethod]
        public async Task GitHub_IsAskedOnceAnHour_AndAtOnceWhenTheGameVersionChanges()
        {
            var github = new FakeGitHub { Answer = _ => FakeGitHub.Ok(ListJson) };
            var notes = new GameReleaseNotes(github.Send);

            var first = await notes.GetAsync("0.9.7.0a");
            var second = await notes.GetAsync("0.9.7.0a");

            Assert.AreEqual(2, first.Count);
            Assert.AreSame(first, second);
            Assert.AreEqual(1, github.Requests.Count, "Within the hour the list read before is used.");
            Assert.IsNull(notes.LastProblem);

            var request = github.Requests[0];
            Assert.AreEqual("https://api.github.com/repos/zerratar/Ravenfall-Legacy/releases?per_page=100&page=1", request.RequestUri.ToString());
            Assert.IsTrue(request.Headers.Contains("User-Agent"), "GitHub refuses a request without one.");
            Assert.IsFalse(request.Headers.Contains("Authorization"));
            Assert.IsFalse(request.Headers.Contains("If-None-Match"));

            // A release went up: the list has not changed for GitHub's cache yet, or it has.
            github.Answer = _ => new HttpResponseMessage(HttpStatusCode.NotModified);
            var third = await notes.GetAsync("0.9.8.0");

            Assert.AreEqual(2, github.Requests.Count);
            Assert.AreEqual("\"one\"", github.Requests[1].Headers.GetValues("If-None-Match").Single());
            Assert.AreSame(first, third, "Not modified: the list from before.");
            Assert.IsNull(notes.LastProblem);

            await notes.GetAsync("0.9.8.0");
            Assert.AreEqual(2, github.Requests.Count);

            await notes.GetAsync("0.9.8.0", now: true);
            Assert.AreEqual(3, github.Requests.Count, "The button asks whatever the hour says.");
        }

        [TestMethod]
        public async Task WhenGitHubRefuses_TheListFromBeforeStays_AndTheProblemIsSaid()
        {
            var github = new FakeGitHub { Answer = _ => new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("{\"message\":\"API rate limit exceeded\"}") } };
            var notes = new GameReleaseNotes(github.Send);

            Assert.IsNull(await notes.GetAsync("0.9.8.0"), "Never read: there is no list, which is not an empty one.");
            StringAssert.Contains(notes.LastProblem, "403");

            github.Answer = _ => FakeGitHub.Ok(ListJson);
            var list = await notes.GetAsync("0.9.8.0", now: true);
            Assert.AreEqual(2, list.Count);
            Assert.IsNull(notes.LastProblem);

            github.Answer = _ => throw new HttpRequestException("No such host is known.");
            Assert.AreSame(list, await notes.GetAsync("0.9.8.0", now: true));
            StringAssert.Contains(notes.LastProblem, "could not be reached");

            github.Answer = _ => FakeGitHub.Ok("[]");
            Assert.AreSame(list, await notes.GetAsync("0.9.8.0", now: true), "No releases at all is a wrong answer.");
            StringAssert.Contains(notes.LastProblem, "no releases");
        }

        [TestMethod]
        public async Task AFullPage_IsFollowedByTheNext()
        {
            string Page(int from, int count) => "[" + string.Join(",", Enumerable.Range(from, count).Select(i =>
                "{\"tag_name\":\"v0.1." + i + "a-alpha\",\"published_at\":\"2022-01-01T00:00:00Z\",\"body\":\"Notes " + i + ".\"}")) + "]";

            var github = new FakeGitHub
            {
                Answer = request => request.RequestUri.Query.EndsWith("page=1") ? FakeGitHub.Ok(Page(1, 100)) : FakeGitHub.Ok(Page(101, 30), etag: null)
            };

            var list = await new GameReleaseNotes(github.Send).GetAsync();

            Assert.AreEqual(130, list.Count);
            Assert.AreEqual(2, github.Requests.Count);
            StringAssert.EndsWith(github.Requests[1].RequestUri.Query, "page=2");
        }

        // ---- asking for a refresh from outside ---------------------------------------------------

        [TestMethod]
        public async Task ARefreshAskedForFromOutside_Starts_ButNotTwiceInTwoMinutes()
        {
            var now = new DateTime(2026, 12, 2, 18, 45, 0, DateTimeKind.Utc);
            var reasons = new List<string>();
            var gate = new KnowledgeRefreshGate(reason => { lock (reasons) reasons.Add(reason); return Task.CompletedTask; }, () => now);

            Assert.IsTrue(gate.TryStart("dev-news post", out var wait));
            Assert.AreEqual(TimeSpan.Zero, wait);
            await gate.Running;

            now = now.AddSeconds(30);
            Assert.IsFalse(gate.TryStart("again", out wait), "Finished, but asked for half a minute ago.");
            Assert.AreEqual(TimeSpan.FromSeconds(90), wait);

            now = now.AddSeconds(90);
            Assert.IsTrue(gate.TryStart("3 minutes later", out wait));
            await gate.Running;

            CollectionAssert.AreEqual(new[] { "dev-news post", "3 minutes later" }, reasons);
        }

        [TestMethod]
        public async Task ARefreshThatStillRuns_IsNotJoinedByASecond_AndAFailedOneDoesNotLockTheNextOut()
        {
            var now = new DateTime(2026, 12, 2, 18, 45, 0, DateTimeKind.Utc);
            var started = 0;
            var finish = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var gate = new KnowledgeRefreshGate(async reason =>
            {
                System.Threading.Interlocked.Increment(ref started);
                await finish.Task;
                throw new InvalidOperationException("GitHub was away.");
            }, () => now);

            Assert.IsTrue(gate.TryStart("first", out _));

            now = now.AddMinutes(5);
            Assert.IsFalse(gate.TryStart("second", out var wait), "Long enough ago, but the first has not finished.");
            Assert.IsTrue(wait > TimeSpan.Zero);

            finish.SetResult(true);
            await gate.Running;

            Assert.IsTrue(gate.TryStart("third", out _), "The first one failed. That is no reason to refuse.");
            await gate.Running;
            Assert.AreEqual(2, started);
        }
    }
}
