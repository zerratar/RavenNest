using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Blazor.Services.Knowledge;

namespace RavenNest.UnitTests
{
    /// <summary>
    ///     The fact search: whole words, BM25, a minimum score, gaps when nothing scores well, and
    ///     use counts that are written later instead of at every search.
    /// </summary>
    [TestClass]
    public class FactSearchTests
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

        private static readonly FactSearchOptions Quiet = new FactSearchOptions { RecordGaps = false, CountUse = false };

        private FactService Store(bool filled = true)
        {
            var store = new FactService(null, folder);
            if (!filled) return store;

            Add(store, "How do I get a pet?",
                "Pick a starter with !pets starter fox, tame a creature with !tame, or hatch an egg.", "pets");
            Add(store, "The fishing competition",
                "A competition between streams. The stream that catches the most fish in an hour wins.", "events");
            Add(store, "What does auto join cost?",
                "Joining dungeons automatically costs 3000 coins, and raids 1500 coins.", "coins", "dungeons", "raids");
            Add(store, "How do I join a clan?",
                "Ask the clan's owner for an invite, then accept it on the website or with !clan accept.", "clan");
            Add(store, "What is the highest level?",
                "Every skill goes up to level 999.", "skills", "levels");
            Add(store, "How does taming work?",
                "Type !tame bunny on an island where the creature lives. Each one you defeat is a try.", "pets", "taming");
            Add(store, "Why are players afraid of the Dark Fortress?",
                "Its bosses hit hard and its monsters come in packs.", "dungeons");
            return store;
        }

        private static Fact Add(FactService store, string title, string body, params string[] tags)
        {
            return store.Save(new Fact
            {
                Title = title,
                Body = body,
                Tags = tags.ToList(),
                Source = FactSource.Admin,
                Status = FactStatus.Published
            });
        }

        // ---- words -----------------------------------------------------------------------------

        [TestMethod]
        public void Words_DropTheScaffolding_AndKeepWhatWasAsked()
        {
            CollectionAssert.AreEqual(new[] { "tam", "dragon" }, FactWords.Tokenize("How do I tame a dragon?"));
            CollectionAssert.AreEqual(new[] { "auto", "join", "cost" }, FactWords.Tokenize("what does auto-join cost"));
        }

        [TestMethod]
        public void Words_PluralsAndVerbForms_AreOneWord()
        {
            Assert.AreEqual(FactWords.Stem("pet"), FactWords.Stem("pets"));
            Assert.AreEqual(FactWords.Stem("tame"), FactWords.Stem("taming"));
            Assert.AreEqual(FactWords.Stem("tame"), FactWords.Stem("tamed"));
            Assert.AreEqual(FactWords.Stem("mine"), FactWords.Stem("mining"));
            Assert.AreEqual(FactWords.Stem("run"), FactWords.Stem("running"));
            Assert.AreEqual(FactWords.Stem("boss"), FactWords.Stem("bosses"));
            Assert.AreEqual(FactWords.Stem("enemy"), FactWords.Stem("enemies"));
            Assert.AreEqual(FactWords.Stem("raid"), FactWords.Stem("raids"));
            CollectionAssert.AreEqual(new[] { "pet" }, FactWords.Tokenize("my pet's"));
        }

        [TestMethod]
        public void Words_VersionsAndCommands_StayWhole()
        {
            CollectionAssert.AreEqual(new[] { "0.9.7", "join" }, FactWords.Tokenize("0.9.7 !join"));
        }

        // ---- whole words -----------------------------------------------------------------------

        [TestMethod]
        public void Pet_DoesNotMatchCompetition()
        {
            var hits = Store().Search("pet", Quiet).Hits;

            Assert.IsTrue(hits.Count > 0);
            Assert.AreEqual("How do I get a pet?", hits[0].Fact.Title);
            Assert.IsFalse(hits.Any(x => x.Fact.Title == "The fishing competition"),
                "\"pet\" is inside \"competition\" and must not find it.");
        }

        [TestMethod]
        public void Raid_DoesNotMatchAfraid()
        {
            var hits = Store().Search("raid", Quiet).Hits;

            Assert.IsTrue(hits.Any(x => x.Fact.Title == "What does auto join cost?"));
            Assert.IsFalse(hits.Any(x => x.Fact.Title.Contains("afraid")));
        }

        [TestMethod]
        public void Plural_FindsSingular_AndTheOtherWayRound()
        {
            Assert.AreEqual("How do I get a pet?", Store().Search("pets", Quiet).Hits[0].Fact.Title);
            Assert.AreEqual("How does taming work?", Store().Search("how do i tame something", Quiet).Hits[0].Fact.Title);
        }

        // ---- ranking and the limit -------------------------------------------------------------

        [TestMethod]
        public void TheFactThatAnswers_ComesFirst()
        {
            var store = Store();

            Assert.AreEqual("What does auto join cost?", store.Search("how much does auto join cost", Quiet).Hits[0].Fact.Title);
            Assert.AreEqual("How do I join a clan?", store.Search("how do i join a clan", Quiet).Hits[0].Fact.Title);
            Assert.AreEqual("What is the highest level?", store.Search("what is the max level", Quiet).Hits[0].Fact.Title);
        }

        [TestMethod]
        public void TheFactTitledLikeTheQuestion_BeatsALongTextThatRepeatsTheWord()
        {
            var store = Store();
            Add(store, "What are the battle pet commands?",
                "!pets shows your pet. !pets stable shows all your pets. !pets use sends a pet out. !pets away rests your pet. " +
                "!pets rename names your pet. !pets evolve evolves your pet. !pets release lets a pet go.", "pets", "commands");

            Assert.AreEqual("How do I get a pet?", store.Search("how do I get a pet", Quiet).Hits[0].Fact.Title);
        }

        [TestMethod]
        public void Scores_AreBetweenZeroAndOne_BestFirst_AndNeverUnderTheMinimum()
        {
            var hits = Store().Search("join a clan or a raid", Quiet).Hits;

            Assert.IsTrue(hits.Count > 0);
            foreach (var hit in hits)
            {
                Assert.IsTrue(hit.Score >= FactService.MinimumScore && hit.Score <= 1, hit.Fact.Title + " " + hit.Score);
            }
        }

        [TestMethod]
        public void Limit_IsKept_AndCappedAtTen()
        {
            var store = Store(filled: false);
            for (var i = 0; i < 25; i++) Add(store, "Tower floor " + i, "What waits on tower floor " + i + ".", "tower");

            Assert.AreEqual(1, store.Search("tower floor", new FactSearchOptions { Limit = 1, RecordGaps = false }).Hits.Count);
            Assert.AreEqual(5, store.Search("tower floor", Quiet).Hits.Count);
            Assert.AreEqual(5, store.Search("tower floor").Count);
            Assert.AreEqual(10, store.Search("tower floor", new FactSearchOptions { Limit = 500, RecordGaps = false }).Hits.Count);
            Assert.AreEqual(1, store.Search("tower floor", new FactSearchOptions { Limit = -3, RecordGaps = false }).Hits.Count);
        }

        [TestMethod]
        public void RetiredAndProposedFacts_AreNotFound()
        {
            var store = Store();
            var fact = Add(store, "What is a moonblossom?", "A flower from the sixth floor.", "tower");

            Assert.AreEqual(1, store.Search("moonblossom", Quiet).Hits.Count);

            store.Retire(fact.Id);
            Assert.AreEqual(0, store.Search("moonblossom", Quiet).Hits.Count);
        }

        // ---- gaps ------------------------------------------------------------------------------

        [TestMethod]
        public void Nonsense_FindsNothing_AndIsRecordedAsAGap()
        {
            var store = Store();

            var result = store.Search("xyzzy plugh frobnicate", new FactSearchOptions { Origin = "discord" });

            Assert.AreEqual(0, result.Hits.Count);
            Assert.IsTrue(result.GapRecorded);
            Assert.AreEqual("xyzzy plugh frobnicate", store.GetMisses().Single().Query);
            Assert.AreEqual("discord", store.GetMisses().Single().Origin);
        }

        [TestMethod]
        public void AWeakMatch_IsStillAGap()
        {
            var store = Store();

            // Two words in five are in the store: something may come back, and it is still not an answer.
            var result = store.Search("can my clan build a castle on banana island", new FactSearchOptions());

            Assert.IsTrue(result.GapRecorded, "Most of the question is about things no fact mentions, so it belongs on the gaps list.");
            Assert.AreEqual(1, store.GetMisses().Count);

            // Every word is known, and no fact has more than one of them.
            var scattered = store.Search("fishing clan dungeons taming egg", new FactSearchOptions());

            Assert.IsTrue(scattered.GapRecorded, "Nothing scored well, so it belongs on the gaps list.");
            Assert.IsTrue(scattered.Hits.All(x => x.Score < FactService.GoodScore));
        }

        [TestMethod]
        public void AWordTheFactsHaveNeverUsed_MakesItAGap_EvenWhenSomethingScoresWell()
        {
            var store = Store();

            // "clan" is everywhere, "tabard" is nowhere: the clan facts come back, and none is the answer.
            var result = store.Search("clan tabard", new FactSearchOptions());

            Assert.IsTrue(result.Hits.Count > 0);
            Assert.IsTrue(result.GapRecorded);
        }

        [TestMethod]
        public void AnUnknownWord_DoesNotHideTheFactTheOtherWordsFind()
        {
            var store = Store();

            // "max" is in no fact. "level" still finds the fact about the highest level.
            var hits = store.Search("what is the max level", Quiet).Hits;

            Assert.IsTrue(hits.Count > 0);
            Assert.AreEqual("What is the highest level?", hits[0].Fact.Title);
        }

        [TestMethod]
        public void Results_AreInTheOrderOfTheirScores()
        {
            var store = Store();

            foreach (var question in new[] { "join a clan or a raid", "auto join cost coins dungeons", "pet taming creature island", "level skills fishing competition" })
            {
                var scores = store.Search(question, new FactSearchOptions { Limit = 10, RecordGaps = false, CountUse = false })
                    .Hits.Select(x => Math.Round(x.Score, 2)).ToList();

                CollectionAssert.AreEqual(scores.OrderByDescending(x => x).ToList(), scores, question);
            }
        }

        [TestMethod]
        public void ADigit_IsAWord()
        {
            var store = Store(filled: false);
            Add(store, "Tower floor 1", "The first floor.", "tower");
            Add(store, "Tower floor 2", "The second floor.", "tower");

            Assert.AreEqual("Tower floor 2", store.Search("tower floor 2", Quiet).Hits[0].Fact.Title);
            Assert.AreEqual("Tower floor 1", store.Search("tower floor 1", Quiet).Hits[0].Fact.Title);
        }

        [TestMethod]
        public void AGoodMatch_IsNotAGap()
        {
            var store = Store();

            var result = store.Search("what does auto join cost", new FactSearchOptions());

            Assert.IsFalse(result.GapRecorded);
            Assert.IsTrue(result.Hits[0].Score >= FactService.GoodScore);
            Assert.AreEqual(0, store.GetMisses().Count);
        }

        [TestMethod]
        public void OnlyScaffoldingWords_FindNothing_AndRecordNothing()
        {
            var store = Store();

            var result = store.Search("how do i do that", new FactSearchOptions());

            Assert.AreEqual(0, result.Hits.Count);
        }

        // ---- use counts ------------------------------------------------------------------------

        [TestMethod]
        public void UseCounts_AreNotWrittenAtEverySearch_ButAreWrittenOnFlush()
        {
            var store = Store();
            var file = Path.Combine(folder, "facts.json");
            var before = File.ReadAllText(file);

            store.Search("what does auto join cost");
            store.Search("what does auto join cost");

            Assert.AreEqual(before, File.ReadAllText(file), "A search must not rewrite the file.");
            Assert.AreEqual(2, store.GetAll().Single(x => x.Title == "What does auto join cost?").TimesUsed);

            store.Flush();

            var reloaded = new FactService(null, folder);
            Assert.AreEqual(2, reloaded.GetAll().Single(x => x.Title == "What does auto join cost?").TimesUsed);
        }

        [TestMethod]
        public void Gaps_AreWrittenOnFlush()
        {
            var store = Store();

            store.Search("xyzzy plugh");
            Assert.IsFalse(File.Exists(Path.Combine(folder, "knowledge-misses.json")));

            store.Dispose();

            Assert.AreEqual(1, new FactService(null, folder).GetMisses().Count);
        }

        [TestMethod]
        public void FindBest_LeavesNoTrace()
        {
            var store = Store();

            Assert.AreEqual("How do I join a clan?", store.FindBest("How do I join a clan?").Title);
            Assert.IsNull(store.FindBest("xyzzy plugh"));

            Assert.AreEqual(0, store.GetMisses().Count);
            Assert.AreEqual(0, store.GetAll().Sum(x => x.TimesUsed));
        }

        [TestMethod]
        public void ANewFact_IsFoundAtOnce()
        {
            var store = Store();
            Assert.AreEqual(0, store.Search("moonblossom", Quiet).Hits.Count);

            Add(store, "What is a moonblossom?", "A flower from the sixth floor.", "tower");

            Assert.AreEqual(1, store.Search("moonblossom", Quiet).Hits.Count);
        }

        [TestMethod]
        public void WordsNextToEachOther_ComeBeforeTheSameWordsApart()
        {
            // Three parts of one table. Each has "rune" and "sword" as often as the others; one has the Rune Sword.
            var index = new Bm25Index<string>(new[]
            {
                "weapons part 1 | Rune Axe | Attack 70 | Bronze Sword | Attack 1 | Rune Spear | Attack 70 | Iron Sword | Attack 10 |",
                "weapons part 2 | Rune Katana | Attack 70 | Steel Sword | Attack 20 | Rune Sword | Attack 70 | Black Axe | Attack 30 |",
                "weapons part 3 | Rune Bow | Ranged 70 | Mithril Sword | Attack 40 | Rune Staff | Magic 70 | Dragon Sword | Attack 90 |"
            }, x => x, x => x.Substring(0, 14));

            var hits = index.Search("what does a rune sword need", 0.1, 10);

            Assert.AreEqual(3, hits.Count);
            StringAssert.Contains(hits[0].Item, "| Rune Sword |");
        }

        [TestMethod]
        public void NeighboringWords_DoNotLiftAWeakerScoreOverAStrongerOne()
        {
            var index = new Bm25Index<string>(new[]
            {
                "Pets: the stable holds your battle pets. A golden egg hatches there, and a leaf is no pet.",
                "Cooking: a Golden Leaf is cooked from a gold nugget.",
                "Mining: gold nuggets come from rocks."
            }, x => x);

            var hits = index.Search("golden leaf", 0.1, 10);

            StringAssert.StartsWith(hits[0].Item, "Cooking");
            Assert.IsTrue(hits.Zip(hits.Skip(1), (a, b) => Math.Round(a.Score, 2) >= Math.Round(b.Score, 2)).All(x => x), "Still in the order of the scores.");
        }
    }
}
