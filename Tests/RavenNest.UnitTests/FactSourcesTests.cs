using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Blazor.Services.Announcements;
using RavenNest.Blazor.Services.Knowledge;
using RavenNest.Combat;

namespace RavenNest.UnitTests
{
    /// <summary>
    ///     Where the generated facts come from (news, commands, the guides' data, how to play), and
    ///     what the store does with them: stable ids, a link on every one, wiki facts last.
    /// </summary>
    [TestClass]
    public class FactSourcesTests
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

        private static Fact Generated(string title, string body = "Body.") =>
            new Fact { Title = title, Body = body, SourceUrl = "https://www.ravenfall.stream/x" };

        // ---- stable ids ------------------------------------------------------------------------

        [TestMethod]
        public void GeneratedFacts_KeepTheirIds_AcrossRefreshesAndRestarts()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Derived, new[] { Generated("What is the highest level?"), Generated("What skills are there?") }, "the code");
            var first = store.GetAll().ToDictionary(x => x.Title, x => x.Id);

            store.ReplaceGenerated(FactSource.Derived, new[] { Generated("What skills are there?"), Generated("What is the highest level?", "Changed.") }, "the code");
            var second = store.GetAll().ToDictionary(x => x.Title, x => x.Id);

            var restarted = new FactService(null, folder);
            restarted.ReplaceGenerated(FactSource.Derived, new[] { Generated("  what is the HIGHEST level? ") }, "the code");

            CollectionAssert.AreEquivalent(first.ToList(), second.ToList());
            Assert.AreEqual(first["What is the highest level?"], restarted.GetAll().Single().Id);
            Assert.AreEqual(FactIds.For(FactSource.Derived, "What is the highest level?"), first["What is the highest level?"]);
        }

        [TestMethod]
        public void TheSameTitle_InAnotherSource_IsAnotherFact()
        {
            Assert.AreNotEqual(FactIds.For(FactSource.Derived, "Pets"), FactIds.For(FactSource.Wiki, "Pets"));
            Assert.AreNotEqual(FactIds.For(FactSource.Wiki, "Pets"), FactIds.For(FactSource.Wiki, "Pets", 2));
        }

        [TestMethod]
        public void TwoFactsWithOneTitle_BothStay()
        {
            var store = Store();
            var count = store.ReplaceGenerated(FactSource.Wiki, new[] { Generated("Enchanting: Overview", "One."), Generated("Enchanting: Overview", "Two.") }, "the community wiki");

            Assert.AreEqual(2, count);
            Assert.AreEqual(2, store.GetAll().Select(x => x.Id).Distinct().Count());
        }

        [TestMethod]
        public void Replacing_KeepsTheUseCount_AndDropsWhatNoLongerGenerates()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Derived, new[] { Generated("Moonblossom Keep", "The sixth floor."), Generated("Emberforge Deeps", "The fifth floor.") }, "the code");
            store.Search("moonblossom keep");
            store.Search("moonblossom keep");

            store.ReplaceGenerated(FactSource.Derived, new[] { Generated("Moonblossom Keep", "The sixth floor, a castle.") }, "the code");

            var left = store.GetAll().Single();
            Assert.AreEqual("The sixth floor, a castle.", left.Body);
            Assert.AreEqual(2, left.TimesUsed);
            Assert.IsNotNull(left.UpdatedUtc);
        }

        [TestMethod]
        public void Replacing_OneSource_LeavesTheOthersAndTheHandWrittenAlone()
        {
            var store = Store();
            var written = store.Save(new Fact { Title = "Written by hand", Body = "Body", Source = FactSource.Admin, Status = FactStatus.Published });
            store.ReplaceGenerated(FactSource.News, new[] { Generated("A news section") }, "the news");
            store.ReplaceGenerated(FactSource.Command, new[] { Generated("The !join command") }, "the bot");

            store.ReplaceGenerated(FactSource.News, new Fact[0], "the news");

            var titles = store.GetAll().Select(x => x.Title).ToList();
            CollectionAssert.AreEquivalent(new[] { "Written by hand", "The !join command" }, titles);
            Assert.AreEqual(written.Id, store.GetAll().Single(x => x.Source == FactSource.Admin).Id);
        }

        [TestMethod]
        public void ARefreshThatChangesNothing_WritesNothing()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Guide, HowToPlayFacts.Generate(), "the how to play page");
            var file = Path.Combine(folder, "facts.json");
            var stamp = File.GetLastWriteTimeUtc(file);
            var before = File.ReadAllText(file);

            System.Threading.Thread.Sleep(30);
            store.ReplaceGenerated(FactSource.Guide, HowToPlayFacts.Generate(), "the how to play page");

            Assert.AreEqual(stamp, File.GetLastWriteTimeUtc(file));
            Assert.AreEqual(before, File.ReadAllText(file));
        }

        // ---- wiki ------------------------------------------------------------------------------

        [TestMethod]
        public void WikiFacts_ComeAfterEverythingElse_AndArePossiblyOutdated()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Guide, HowToPlayFacts.Generate(), "the how to play page");
            store.ReplaceFromWiki(new[]
            {
                new Fact { Title = "Enchanting", Body = "The enchanting cooldown lasts an hour, says the wiki.", Tags = new List<string> { "wiki", "enchanting" } }
            });
            store.Save(new Fact { Title = "Clan skills", Body = "A clan can train enchanting together.", Source = FactSource.Admin, Status = FactStatus.Published });

            var hits = store.Search("enchanting cooldown", Quiet).Hits;

            Assert.AreEqual(2, hits.Count);
            Assert.AreEqual(FactSource.Admin, hits[0].Fact.Source);
            Assert.AreEqual(FactSource.Wiki, hits[1].Fact.Source);
            Assert.IsTrue(hits[1].Score > hits[0].Score, "The wiki fact scored better and still comes second.");
            Assert.IsTrue(hits[1].Fact.IsPossiblyOutdated);
            Assert.IsFalse(hits[0].Fact.IsPossiblyOutdated);
        }

        // ---- known issues ----------------------------------------------------------------------

        [TestMethod]
        public void AKnownIssue_RunsOut_AndIsFlaggedForReview()
        {
            var store = Store();
            var now = DateTime.UtcNow;

            var current = store.Save(new Fact { Title = "Tower map is blank", Body = "Known, being fixed.", Status = FactStatus.Published, KnownIssue = true, KnownIssueUntilUtc = now.AddDays(7) });
            var old = store.Save(new Fact { Title = "Boats sink at Kyo", Body = "Known, being fixed.", Status = FactStatus.Published, KnownIssue = true, KnownIssueUntilUtc = now.AddDays(-1) });
            var open = store.Save(new Fact { Title = "Chat is slow", Body = "Known.", Status = FactStatus.Published, KnownIssue = true });

            Assert.IsTrue(current.IsKnownIssueAt(now));
            Assert.IsFalse(old.IsKnownIssueAt(now));
            Assert.IsTrue(open.IsKnownIssueAt(now));

            Assert.AreEqual(1, store.ExpireKnownIssues());
            Assert.AreEqual(0, store.ExpireKnownIssues());

            Assert.AreEqual(FactStatus.Stale, store.Get(old.Id).Status);
            Assert.IsTrue(store.Get(old.Id).IsPossiblyOutdated);
            Assert.AreEqual(FactStatus.Published, store.Get(current.Id).Status);
            Assert.AreEqual(FactStatus.Published, store.Get(open.Id).Status);
        }

        // ---- news ------------------------------------------------------------------------------

        private static Announcement Post(string title, string body, DateTime? published, Guid? id = null)
        {
            return new Announcement
            {
                Id = id ?? Guid.NewGuid(),
                Title = title,
                Slug = AnnouncementService.Slugify(title),
                Summary = "The summary.",
                Body = body,
                Author = "Zerratar",
                Kind = AnnouncementKind.Update,
                CreatedUtc = DateTime.UtcNow.AddDays(-2),
                PublishedUtc = published
            };
        }

        [TestMethod]
        public void News_IsOneFactPerSection_WithTheVersionAndALink()
        {
            var post = Post("Ravenfall 0.9.6: boats",
                "The lead paragraph.\n\n## Your own boat\n\nBuild one with `!boat`. Read [more](/boats).\n\n## Fishing\n\nFish bite faster.\n",
                DateTime.UtcNow.AddDays(-1));

            var facts = NewsFacts.Generate(new[] { post });

            Assert.AreEqual(3, facts.Count);
            Assert.AreEqual("Ravenfall 0.9.6: boats", facts[0].Title);
            StringAssert.Contains(facts[0].Body, "The summary.");
            StringAssert.Contains(facts[0].Body, "The lead paragraph.");
            Assert.AreEqual("Your own boat (Ravenfall 0.9.6)", facts[1].Title);
            StringAssert.Contains(facts[1].Body, "(https://www.ravenfall.stream/boats)");
            Assert.AreEqual("Fishing (Ravenfall 0.9.6)", facts[2].Title);

            foreach (var fact in facts)
            {
                Assert.AreEqual("0.9.6", fact.Version);
                Assert.AreEqual("https://www.ravenfall.stream/news/" + post.Slug, fact.SourceUrl);
                Assert.AreEqual(FactSource.News, fact.Source);
                CollectionAssert.Contains(fact.Tags, "0.9.6");
            }
        }

        [TestMethod]
        public void News_AParagraphWithABoldLeadIn_IsASectionToo()
        {
            var post = Post("Ravenfall 0.9.7: the new combat",
                "Three ideas cover most of it.\r\n\r\n**Roles.** What you train decides your part.\r\n\r\n**Elements.** Many enemies strike with fire.\r\n\r\n- **Mithril**: not a section\r\n\r\n## The tower\r\n\r\nA climb.\r\n",
                DateTime.UtcNow.AddDays(-1));

            var titles = NewsFacts.Generate(new[] { post }).Select(x => x.Title).ToList();

            CollectionAssert.AreEqual(new[]
            {
                "Ravenfall 0.9.7: the new combat",
                "Roles (Ravenfall 0.9.7)",
                "Elements (Ravenfall 0.9.7)",
                "The tower (Ravenfall 0.9.7)"
            }, titles);

            var elements = NewsFacts.Generate(new[] { post }).Single(x => x.Title.StartsWith("Elements"));
            StringAssert.StartsWith(elements.Body, "**Elements.** Many enemies strike with fire.");
            StringAssert.Contains(elements.Body, "**Mithril**: not a section", "A bold word in a list is not a section; it stays where it stands.");
        }

        [TestMethod]
        public void News_Drafts_AndPostsNotYetOut_AreNotFacts()
        {
            var draft = Post("Ravenfall 0.9.9: secrets", "## The new island\n\nNobody may know yet.", null);
            var scheduled = Post("Ravenfall 0.9.9: more secrets", "## The new boss\n\nNobody may know yet.", DateTime.UtcNow.AddDays(3));

            Assert.AreEqual(0, NewsFacts.Generate(new[] { draft, scheduled }).Count);
            Assert.AreEqual(0, NewsFacts.Generate(null).Count);
        }

        [TestMethod]
        public void News_TheReleasePostThatShipsWithTheServer_CarriesItsOwnVersion()
        {
            var release = ReleaseNews.Posts[0];
            var post = Post(release.Post.Title, release.Post.Body, DateTime.UtcNow.AddDays(-1), release.Id);

            var facts = NewsFacts.Generate(new[] { post });

            Assert.IsTrue(facts.Count > 5, "One fact per section of the release post.");
            Assert.IsTrue(facts.All(x => x.Version == release.Version.ToString()));
            Assert.IsTrue(facts.Any(x => x.Title.StartsWith("The tower (Ravenfall ")));
            Assert.IsTrue(facts.All(x => x.Body.Length <= 2100));
        }

        // ---- commands --------------------------------------------------------------------------

        private const string CommandsJson = @"[
            { ""Name"": ""use"", ""Description"": ""Use an item from your inventory."", ""Category"": ""Items"", ""UsageExample"": ""!use health potion"",
              ""Options"": [ { ""Name"": ""item"", ""Type"": ""String"", ""Description"": ""Which item you want to use"", ""IsRequired"": true } ] },
            { ""Name"": ""drink"", ""Alias"": ""use"", ""Description"": ""Use an item from your inventory."", ""Category"": ""Items"" },
            { ""Name"": ""eat"", ""Alias"": ""drink"", ""Description"": ""Use an item from your inventory."", ""Category"": ""Items"" },
            { ""Name"": ""raid"", ""Description"": ""Join the raid."", ""Category"": ""Events"" },
            { ""Name"": ""raidwar"", ""Alias"": ""raid"", ""Description"": ""Start a raid war against another stream."", ""Category"": ""Events"", ""RequiresBroadcaster"": true },
            { ""Name"": ""sail"", ""Description"": ""Sail between the islands."", ""Category"": ""Sailing"",
              ""Options"": [ { ""Name"": ""destination"", ""Description"": ""Where to"", ""IsRequired"": false, ""Choices"": [ ""Home"", ""Kyo"" ] } ] }
        ]";

        [TestMethod]
        public void Commands_AreOneFactEach_WithAliasesFoldedIn()
        {
            var facts = CommandFacts.GenerateFromJson(CommandsJson);

            CollectionAssert.AreEqual(
                new[] { "The !raid command", "The !raidwar command", "The !sail command", "The !use command (!drink, !eat)" },
                facts.Select(x => x.Title).ToList());

            var use = facts.Single(x => x.Title.StartsWith("The !use"));
            StringAssert.Contains(use.Body, "`!use health potion`");
            StringAssert.Contains(use.Body, "item (needed)");
            StringAssert.Contains(use.Body, "`!drink`");
            CollectionAssert.Contains(use.Tags, "eat");

            var war = facts.Single(x => x.Title == "The !raidwar command");
            StringAssert.Contains(war.Body, "See also `!raid`");
            StringAssert.Contains(war.Body, "Only the streamer");

            StringAssert.Contains(facts.Single(x => x.Title == "The !sail command").Body, "Choices: Home, Kyo.");
            Assert.IsTrue(facts.All(x => x.SourceUrl == "https://www.ravenfall.stream/commands" && x.Source == FactSource.Command));
        }

        [TestMethod]
        public void Commands_ABrokenOrMissingFile_GivesNothing_RatherThanThrowing()
        {
            Assert.AreEqual(0, CommandFacts.GenerateFromJson("not json").Count);
            Assert.AreEqual(0, CommandFacts.GenerateFromJson(null).Count);
            Assert.AreEqual(0, CommandFacts.Generate(Path.Combine(folder, "nothing-here.json")).Count);
        }

        // ---- the guides' data ------------------------------------------------------------------

        [TestMethod]
        public void Tower_NothingAboveTheRevealGate_BecomesAFact()
        {
            // Part 3 of floor 1 is the highest any stream has reached.
            var facts = DerivedFacts.Generate(null, towerRevealed: 3);
            var tower = facts.Where(x => x.Tags.Contains("tower")).ToList();

            Assert.IsTrue(tower.Any(x => x.Title == DerivedFacts.PartTitle(Tower.Get(3))));
            Assert.IsFalse(tower.Any(x => x.Title == DerivedFacts.PartTitle(Tower.Get(4))));
            Assert.IsTrue(tower.Any(x => x.Title.StartsWith("Tower floor 1: ")));
            Assert.IsFalse(tower.Any(x => x.Title.StartsWith("Tower floor 2: ")));

            var everything = string.Join("\n", facts.Select(x => x.Title + "\n" + x.Body));

            foreach (var part in Tower.Floors.Where(x => x.Number > 3))
            {
                Assert.IsFalse(everything.Contains(part.Name), "A hidden part is named: " + part.Name);
                if (part.Boss != null && !string.IsNullOrEmpty(part.Boss.Name))
                {
                    Assert.IsFalse(everything.Contains(part.Boss.Name), "A hidden guardian is named: " + part.Boss.Name);
                }
            }

            foreach (var band in Tower.Bands.Where(x => x.Number > 1))
            {
                Assert.IsFalse(everything.Contains(band.Name), "A hidden floor is named: " + band.Name);
            }
        }

        [TestMethod]
        public void Tower_AFloorsBoss_IsNamedOnlyOnceItsLastPartIsReached()
        {
            var first = Tower.Bands[0];
            var boss = Tower.Get(first.LastFloor).Boss.Name;

            var before = DerivedFacts.Generate(null, towerRevealed: first.LastFloor - 1).Single(x => x.Title.StartsWith("Tower floor 1: "));
            var after = DerivedFacts.Generate(null, towerRevealed: first.LastFloor).Single(x => x.Title.StartsWith("Tower floor 1: "));

            Assert.IsFalse(before.Body.Contains(boss));
            StringAssert.Contains(after.Body, boss);
        }

        [TestMethod]
        public void Derived_CoversTheGuides_AndEveryFactHasALinkAndABody()
        {
            var facts = DerivedFacts.Generate(null, towerRevealed: 1);

            Assert.IsTrue(facts.Any(x => x.Title == "How do skill trees and skill points work?"));
            Assert.IsTrue(facts.Any(x => x.Title == "The Might skill tree"));
            Assert.IsTrue(facts.Any(x => x.Title == "How do I get a battle pet?"));
            Assert.IsTrue(facts.Any(x => x.Title.StartsWith("Battle pet: ")));
            Assert.IsTrue(facts.Any(x => x.Title == "What do the Patreon tiers give?" && x.Body.Contains("Dragon: 5x experience")));
            Assert.IsTrue(facts.Any(x => x.Title == "What is the tower?"));

            foreach (var fact in facts)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(fact.Body), fact.Title);
                Assert.IsTrue((fact.SourceUrl ?? "").StartsWith("https://www.ravenfall.stream/"), fact.Title + " has no link.");
                Assert.AreEqual(FactVisibility.Public, fact.Visibility);
            }

            // One node of every tree, by name.
            foreach (var node in SkillTrees.All)
            {
                Assert.IsTrue(facts.Any(x => x.Title.StartsWith(node.Name + " (")), "No fact for the skill " + node.Name);
            }
        }

        [TestMethod]
        public void HowToPlay_HasItsFacts_WithLinks()
        {
            var facts = HowToPlayFacts.Generate();

            Assert.IsTrue(facts.Count >= 5);
            Assert.IsTrue(facts.All(x => x.Source == FactSource.Guide && x.SourceUrl == "https://www.ravenfall.stream/how-to-play"));
            Assert.IsTrue(facts.Any(x => x.Body.Contains("`!join`")));
        }

        // ---- all of it together ----------------------------------------------------------------

        [TestMethod]
        public void RealQuestions_FindTheRightFacts()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Derived, DerivedFacts.Generate(null, towerRevealed: 12), "the code");
            store.ReplaceGenerated(FactSource.Guide, HowToPlayFacts.Generate(), "the how to play page");
            store.ReplaceGenerated(FactSource.Command, CommandFacts.GenerateFromJson(CommandsJson), "the bot");

            var release = ReleaseNews.Posts[0];
            store.ReplaceGenerated(FactSource.News,
                NewsFacts.Generate(new[] { Post(release.Post.Title, release.Post.Body, DateTime.UtcNow.AddDays(-1), release.Id) }), "the news");

            Expect(store, "how do i start playing", "How do I start playing Ravenfall?");
            Expect(store, "how do I get a pet", "How do I get a battle pet?");
            Expect(store, "what does the dragon patreon tier give", "What do the Patreon tiers give?");
            Expect(store, "what is the tower", "What is the tower?");
            // The floor's own fact names its boss, and so does the fact of its last part, which comes first here.
            Expect(store, "who is the boss of floor 1", "Tower floor 1: " + Tower.Bands[0].Name, within: 3);
            Expect(store, "what does cleave do", "Cleave (Might skill)");
            Expect(store, "what is the max level", "What is the highest level?");
            Expect(store, "how do i reset my skill tree", "How do I reset my skill tree (respec)?");
            Expect(store, "how many skill points do i get", "How many skill points do I get?");
            Expect(store, "how does level sync work in the tower", "How does level sync work in the tower?");
            Expect(store, "what does the !sail command do", "The !sail command");
            Expect(store, "does my character keep training if i close the stream", "Does my character keep playing when I leave the stream?");
            Expect(store, "what gems do i need to evolve my pet", "Which gems does a pet need to evolve?");
            Expect(store, "how many characters can i have", "How many characters can I have?");

            Assert.IsTrue(store.Search("purple monkey dishwasher spaceship", new FactSearchOptions()).GapRecorded);
        }

        private static void Expect(FactService store, string question, string title, int within = 1)
        {
            var result = store.Search(question, new FactSearchOptions { CountUse = false, RecordGaps = false });
            var titles = string.Join(" | ", result.Hits.Select(x => x.Fact.Title + " " + x.Score));

            Assert.IsTrue(result.Hits.Count > 0, "\"" + question + "\" found nothing.");
            Assert.IsTrue(result.Hits.Take(within).Any(x => x.Fact.Title == title), "\"" + question + "\" found: " + titles);
            Assert.IsTrue(result.Hits[0].Score >= FactService.GoodScore, "\"" + question + "\" scored only " + result.Hits[0].Score);
        }
    }
}
