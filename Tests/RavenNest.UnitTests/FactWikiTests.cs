using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Blazor.Services.Knowledge;

namespace RavenNest.UnitTests
{
    /// <summary>
    ///     Facts from the website's own wiki: a fact per page or section, linked to it, the live data blocks as their
    ///     values, long tables in parts, pages for a game version that is not out left out, and a wiki fact ranked
    ///     and trusted like any other.
    /// </summary>
    [TestClass]
    public class FactWikiTests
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

        private static readonly Version Released = new Version(0, 9, 7, 0);

        private static WikiFactPage Page(string title, string markdown, string categories = "Ravenfall", string aliases = "") =>
            new WikiFactPage
            {
                Title = title,
                Slug = title.Replace(' ', '_'),
                Markdown = markdown,
                Categories = categories.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                Aliases = aliases.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            };

        private static List<Fact> Facts(params WikiFactPage[] pages) => WikiFacts.Generate(pages, null, Released);

        private static string Words(int count, string word = "lorem") => string.Join(" ", Enumerable.Repeat(word, count)) + ".";

        // ---- pages and sections -----------------------------------------------------------------

        [TestMethod]
        public void AShortPage_IsOneFact_LinkedToThePageOnTheSite()
        {
            var facts = Facts(Page("Vendor", "The vendor buys what you do not need.\r\n\r\n## Selling\r\n\r\n`!sell rune sword` sells one.\r\n", aliases: "Shop; Store#selling"));

            Assert.AreEqual(1, facts.Count);
            var fact = facts[0];
            Assert.AreEqual("Vendor", fact.Title);
            Assert.AreEqual("https://www.ravenfall.stream/wiki/Vendor", fact.SourceUrl);
            Assert.AreEqual(FactSource.Wiki, fact.Source);
            StringAssert.Contains(fact.Body, "The vendor buys what you do not need.");
            StringAssert.Contains(fact.Body, "## Selling");
            StringAssert.Contains(fact.Body, "`!sell rune sword` sells one.");
            CollectionAssert.AreEqual(new[] { "wiki", "vendor", "shop", "store" }, fact.Tags, "The page's old names are tags, without the section they led to.");
            Assert.IsNull(fact.Version);
        }

        [TestMethod]
        public void ALongPage_IsAFactPerSection_LinkedToTheSection()
        {
            var markdown =
                "Streams climb the tower together.\n\n" +
                "## Floors and parts\n\n" + Words(200) + "\n\n" +
                "## The Guardian's hall\n\n" + Words(200) + "\n\n" +
                "### Rewards\n\nGuardians pay Slayer experience.\n";

            var facts = Facts(Page("The Tower", markdown));

            CollectionAssert.AreEqual(
                new[] { "The Tower", "The Tower: Floors and parts", "The Tower: The Guardian's hall" },
                facts.Select(x => x.Title).ToList());

            Assert.AreEqual("https://www.ravenfall.stream/wiki/The_Tower", facts[0].SourceUrl);
            Assert.AreEqual("https://www.ravenfall.stream/wiki/The_Tower#floors-and-parts", facts[1].SourceUrl);
            Assert.AreEqual("https://www.ravenfall.stream/wiki/The_Tower#the-guardians-hall", facts[2].SourceUrl, "The id the page gives the heading.");

            Assert.AreEqual("Streams climb the tower together.", facts[0].Body);
            StringAssert.Contains(facts[2].Body, "### Rewards", "A small sub section stays with its section.");
            StringAssert.Contains(facts[2].Body, "Guardians pay Slayer experience.");
            CollectionAssert.Contains(facts[1].Tags, "floors and parts");
        }

        [TestMethod]
        public void ASectionTooLongForOneFact_SplitsAtItsSubSections()
        {
            var markdown =
                "About armor.\n\n" +
                "## Sets\n\nEvery set has five pieces.\n\n" +
                "### Bronze\n\n" + Words(250, "bronze") + "\n\n" +
                "### Rune\n\n" + Words(250, "rune") + "\n";

            var facts = Facts(Page("Armor", markdown));

            CollectionAssert.AreEqual(
                new[] { "Armor", "Armor: Sets", "Armor: Sets: Bronze", "Armor: Sets: Rune" },
                facts.Select(x => x.Title).ToList());

            Assert.AreEqual("Every set has five pieces.", facts[1].Body);
            Assert.AreEqual("https://www.ravenfall.stream/wiki/Armor#rune", facts[3].SourceUrl);
            Assert.IsTrue(facts.All(x => x.Body.Length <= WikiFacts.MaxBody));
        }

        [TestMethod]
        public void ALongTable_ContinuesInParts_EachWithItsHeadingRow()
        {
            var rows = string.Join("\n", Enumerable.Range(1, 120).Select(i => "| Sword number " + i + " | Attack " + (i * 5) + " | " + (i * 100) + " coins |"));
            var markdown = "About weapons.\n\n## Swords\n\nEvery sword there is:\n\n| Item | Needs | Vendor pays |\n|---|---|---|\n" + rows + "\n\nSwords are fast.\n";

            var facts = Facts(Page("Weapons", markdown));
            var swords = facts.Where(x => x.Title.StartsWith("Weapons: Swords")).ToList();

            Assert.IsTrue(swords.Count >= 3, "A table of 120 rows does not fit one fact.");
            Assert.AreEqual("Weapons: Swords", swords[0].Title);
            Assert.AreEqual("Weapons: Swords (part 2)", swords[1].Title);

            foreach (var part in swords)
            {
                Assert.IsTrue(part.Body.Length <= WikiFacts.MaxBody + WikiFacts.ShortTail + 2, part.Title + " is " + part.Body.Length + " long.");
                Assert.AreEqual("https://www.ravenfall.stream/wiki/Weapons#swords", part.SourceUrl);
            }

            foreach (var part in swords.Skip(1).Where(x => x.Body.Contains("| Sword number")))
            {
                StringAssert.StartsWith(part.Body, "| Item | Needs | Vendor pays |\n|---|---|---|\n| Sword number", part.Title);
            }

            var all = string.Join("\n", swords.Select(x => x.Body));
            for (var i = 1; i <= 120; i++) StringAssert.Contains(all, "| Sword number " + i + " |", "No row is lost.");
            StringAssert.Contains(swords.Last().Body, "Swords are fast.");
        }

        [TestMethod]
        public void AnEndlessSection_StopsAtTheMostParts_AndSaysThereIsMore()
        {
            var parts = WikiFacts.Parts(string.Join("\n", Enumerable.Range(1, 2000).Select(i => "Line number " + i + " of a very long list.")), 500, 4);

            Assert.AreEqual(4, parts.Count);
            StringAssert.EndsWith(parts[3], "(There is more. The full text is on the page.)");
        }

        [TestMethod]
        public void AHeading_IsNeverTheLastLineOfAPart()
        {
            var text = Words(60) + "\n\n### Later\n\n" + Words(60);

            var parts = WikiFacts.Parts(text, 400, 10);

            Assert.AreEqual(2, parts.Count);
            Assert.IsFalse(parts[0].Contains("### Later"));
            StringAssert.StartsWith(parts[1], "### Later");
        }

        [TestMethod]
        public void ALineLeftOver_StaysWithThePartItEnds()
        {
            var parts = WikiFacts.Parts(Words(60) + "\n\n" + Words(60) + "\n\nSee also: Fishing, Farming.", 400, 10);

            Assert.AreEqual(2, parts.Count);
            StringAssert.EndsWith(parts[1], "See also: Fishing, Farming.");
        }

        [TestMethod]
        public void WikiLinksAndPictures_BecomePlainText_AndSiteLinksAreWhole()
        {
            var facts = Facts(Page("Islands",
                "![Map](/wiki/files/Map.png \"thumb\")\n\nSail from [[Home]] to [[Kyo|the far island]] or see [[Dungeons#Heroic]]. " +
                "The [tower page](/tower) has more, and `[[this]]` is how a link is written.\n"));

            Assert.AreEqual(
                "Sail from Home to the far island or see Dungeons Heroic. The [tower page](https://www.ravenfall.stream/tower) has more, and `[[this]]` is how a link is written.",
                facts.Single().Body);
        }

        [TestMethod]
        public void APageWithNothingToSay_MakesNoFact()
        {
            Assert.AreEqual(0, Facts(Page("Gallery", "![One](/wiki/files/One.png)\n\n![Two](/wiki/files/Two.png)\n")).Count);
            Assert.AreEqual(0, Facts(Page("Empty", "   ")).Count);
        }

        // ---- game versions ----------------------------------------------------------------------

        [TestMethod]
        public void APageForAVersionThatIsNotOut_MakesNoFacts_UntilTheVersionIsOut()
        {
            var next = Page("Sky Islands", "The sky islands open with the next update.", "Ravenfall; Ravenfall 0.9.8");
            var live = Page("Mangrove", "The mangrove is a swamp.", "Ravenfall; Ravenfall 0.9.7");
            var plain = Page("Vendor", "The vendor buys things.");

            var before = WikiFacts.Generate(new[] { next, live, plain }, null, new Version(0, 9, 7, 0));
            CollectionAssert.AreEquivalent(new[] { "Mangrove", "Vendor" }, before.Select(x => x.Title).ToList());
            Assert.AreEqual(1, WikiFacts.CountHeldBack(new[] { next, live, plain }, new Version(0, 9, 7, 0)));
            Assert.AreEqual("0.9.7", before.Single(x => x.Title == "Mangrove").Version, "A page that names its version is stamped with it.");

            var after = WikiFacts.Generate(new[] { next, live, plain }, null, new Version(0, 9, 8, 0));
            CollectionAssert.Contains(after.Select(x => x.Title).ToList(), "Sky Islands");
            Assert.AreEqual("0.9.8", after.Single(x => x.Title == "Sky Islands").Version);
            Assert.AreEqual(0, WikiFacts.CountHeldBack(new[] { next, live, plain }, new Version(0, 9, 8, 0)));
        }

        [TestMethod]
        public void TheVersionComesFromTheCategoryOnly_NeverFromThePagesWording()
        {
            var page = Page("Auto join", "Coming in Ravenfall 0.9.8: auto join gets cheaper. Version 0.9.9 will bring more.");

            Assert.IsNull(WikiFacts.VersionOf(page));
            Assert.AreEqual(1, Facts(page).Count, "Nothing is guessed from the text: an unmarked page is a fact.");

            Assert.AreEqual(new Version(0, 9, 8), WikiFacts.VersionOf(Page("A", "x", "Ravenfall 0.9.8")));
            Assert.AreEqual(new Version(0, 9, 8), WikiFacts.VersionOf(Page("A", "x", "ravenfall v0.9.8a")));
            Assert.AreEqual(new Version(0, 10), WikiFacts.VersionOf(Page("A", "x", "Ravenfall 0.9.8; Ravenfall 0.10")), "The newest of several.");
            Assert.IsNull(WikiFacts.VersionOf(Page("A", "x", "Ravenfall; Ravenfall Wiki; Items; 0.9.8; Ravenfall 2")));
        }

        [TestMethod]
        public void WhenNoReleasedVersionIsKnown_APageForAVersionStaysOut()
        {
            var page = Page("Sky Islands", "Text.", "Ravenfall 0.9.8");

            Assert.AreEqual(0, WikiFacts.Generate(new[] { page }, null, new Version()).Count);
            Assert.AreEqual(0, WikiFacts.Generate(new[] { page }, null, null).Count);
        }

        // ---- the live data blocks ---------------------------------------------------------------

        [TestMethod]
        public void ABlocksText_GoesIntoTheFact_WhereTheBlockStood()
        {
            string Fill(string text) => text.Replace("{{price:Rune Sword}}", "1,200 coins");

            var facts = WikiFacts.Generate(new[] { Page("Vendor", "The vendor pays {{price:Rune Sword}} for a Rune Sword.") }, Fill, Released);

            Assert.AreEqual("The vendor pays 1,200 coins for a Rune Sword.", facts.Single().Body);
        }

        [TestMethod]
        public void ATableBlock_BecomesAMarkdownTable_WithoutItsPictures()
        {
            // as WikiBlocks.ItemTable writes it
            var html =
                "<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th></th><th>Item</th><th>Needs</th><th>Melee power</th><th>Made from</th><th>Vendor pays</th></tr></thead><tbody>" +
                "<tr><td><img class=\"rf-wikiblock__rowpic\" src=\"/imgs/items/a.png\" alt=\"\" loading=\"lazy\" /></td><td><a href=\"/items/1\">Bronze Sword</a></td><td>Attack 1</td><td>12</td>" +
                "<td>2 &times; <a class=\"rf-wikiblock__mini\" href=\"/items/9\"><img class=\"rf-wikiblock__minipic\" src=\"/x.png\" alt=\"\" loading=\"lazy\" />Bronze Bar</a> <span class=\"rf-wikiblock__quiet\">(Crafting 1)</span></td><td>30</td></tr>" +
                "<tr><td><span class=\"rf-wikiblock__rowpic is-empty\" aria-hidden=\"true\"></span></td><td><a href=\"/items/2\">Rune Sword</a></td><td>Attack 50</td><td>1,060</td><td></td><td>1,200</td></tr>" +
                "</tbody></table></div>";

            Assert.AreEqual(
                "| Item | Needs | Melee power | Made from | Vendor pays |\n" +
                "|---|---|---|---|---|\n" +
                "| Bronze Sword | Attack 1 | 12 | 2 × Bronze Bar (Crafting 1) | 30 |\n" +
                "| Rune Sword | Attack 50 | 1,060 | - | 1,200 |",
                WikiFacts.HtmlToText(html).Trim());
        }

        [TestMethod]
        public void ACardBlock_BecomesItsNameAndWhatItSays()
        {
            // as WikiBlocks.ItemCard writes it
            var html =
                "<div class=\"rf-wikiitem\"><div class=\"rf-wikiitem__head\"><img class=\"rf-wikiitem__pic\" src=\"/a.png\" alt=\"\" loading=\"lazy\" />" +
                "<div><a class=\"rf-wikiitem__name\" href=\"/items/2\">Rune Sword</a><span class=\"rf-wikiitem__kind\">Sword, Rune</span></div></div>" +
                "<p class=\"rf-wikiitem__desc\">A sword of rune.</p><dl class=\"rf-wikiitem__facts\">" +
                "<div><dt>Needs</dt><dd>Attack 50</dd></div><div><dt>Melee power</dt><dd>1,060</dd></div><div><dt>The vendor pays</dt><dd>1,200 coins</dd></div>" +
                "</dl><a class=\"rf-wikiitem__more\" href=\"/items/2\">More on the item list</a></div>";

            Assert.AreEqual(
                "**Rune Sword** (Sword, Rune)\n\nA sword of rune.\n- Needs: Attack 50\n- Melee power: 1,060\n- The vendor pays: 1,200 coins",
                WikiFacts.HtmlToText(html).Trim());
        }

        [TestMethod]
        public void AnItemNamedInASentence_IsItsName_NotItsHoverCard()
        {
            // as WikiBlocks.ItemLink writes it
            var html =
                "<span class=\"rf-wikiitemlink\" tabindex=\"0\"><a href=\"/items/2\"><img class=\"rf-wikiitemlink__pic\" src=\"/a.png\" alt=\"\" loading=\"lazy\" />the sword</a>" +
                "<span class=\"rf-wikiitemlink__tip\" role=\"tooltip\"><b>Rune Sword</b><span>Sword, Rune</span><span>Needs Attack 50</span><span>The vendor pays 1,200 coins</span></span></span>";

            Assert.AreEqual("the sword", WikiFacts.HtmlToText(html));
            Assert.AreEqual("1,200 coins", WikiFacts.HtmlToText("<span class=\"rf-wikiblock__value\">1,200 coins</span>"));
        }

        [TestMethod]
        public void ABlockThatCouldNotBeShown_AndTheHighscore_SayNothingOfTheirOwn()
        {
            Assert.AreEqual("", WikiFacts.HtmlToText("<span class=\"rf-wikiblock__problem\">No item is called &quot;Rune Sord&quot;.</span>"));

            var highscore = WikiFacts.HtmlToText("<ol class=\"rf-wikiblock__highscore\"><li><b>SomePlayer</b> <span class=\"rf-wikiblock__quiet\">level 999</span></li></ol><a class=\"rf-wikiitem__more\" href=\"/highscore\">The whole highscore</a>");

            Assert.IsFalse(highscore.Contains("SomePlayer"), "A fact does not name players.");
            StringAssert.Contains(highscore, "https://www.ravenfall.stream/highscore");
        }

        [TestMethod]
        public void ATreeTablesLabels_StayReadable()
        {
            // as WikiBlocks.TreeTable writes a row
            var html =
                "<table class=\"rf-wikiblock__table\"><thead><tr><th>Opens at</th><th>Talent</th><th>Ranks</th></tr></thead><tbody>" +
                "<tr><td>level 50</td><td><b>Last Stand</b> <span class=\"rf-wikiblock__tag\">Guardian ending</span> <span class=\"rf-wikiblock__tag\">active</span></td><td>1</td></tr></tbody></table>";

            StringAssert.Contains(WikiFacts.HtmlToText(html), "| level 50 | Last Stand (Guardian ending) (active) | 1 |");
        }

        // ---- in the store -----------------------------------------------------------------------

        [TestMethod]
        public void AWikiFact_RanksByItsScore_AndIsNotPossiblyOutdated()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Guide, HowToPlayFacts.Generate(), "the how to play page");
            store.ReplaceFromWiki(Facts(Page("Enchanting", "The enchanting cooldown lasts an hour.")));
            store.Save(new Fact { Title = "Clan skills", Body = "A clan can train enchanting together.", Source = FactSource.Admin, Status = FactStatus.Published });

            var hits = store.Search("enchanting cooldown", Quiet).Hits;

            Assert.AreEqual(2, hits.Count);
            Assert.AreEqual(FactSource.Wiki, hits[0].Fact.Source, "The wiki page answers the question best, so it comes first.");
            Assert.IsTrue(hits[0].Score > hits[1].Score);
            Assert.IsFalse(hits[0].Fact.IsPossiblyOutdated);
            Assert.AreEqual("the Ravenfall wiki", hits[0].Fact.CreatedBy);
        }

        [TestMethod]
        public void StaleStillMeansPossiblyOutdated_WhateverTheSource()
        {
            var store = Store();
            store.ReplaceFromWiki(Facts(Page("Enchanting", "The enchanting cooldown lasts an hour.")));
            var wiki = store.GetAll().Single();

            store.MarkStale(wiki.Id, "The cooldown changed.");

            Assert.IsTrue(store.Get(wiki.Id).IsPossiblyOutdated);
        }

        [TestMethod]
        public void TheFactsOfTheOldFandomImport_GoWithTheFirstRefresh()
        {
            var store = Store();
            store.ReplaceGenerated(FactSource.Wiki, new[]
            {
                new Fact { Title = "Enchanting", Body = "Old text from Fandom.", SourceUrl = "https://ravenfall.fandom.com/wiki/Enchanting" },
                new Fact { Title = "Sailing", Body = "A page the new wiki does not have.", SourceUrl = "https://ravenfall.fandom.com/wiki/Sailing" }
            }, "the community wiki");

            var old = store.GetAll().Single(x => x.Title == "Enchanting");
            store.Search("enchanting", new FactSearchOptions { RecordGaps = false });

            store.ReplaceFromWiki(Facts(Page("Enchanting", "The enchanting cooldown lasts an hour.")));

            var now = store.GetAll();
            Assert.AreEqual(1, now.Count, "A page the wiki no longer has is gone.");
            Assert.AreEqual(old.Id, now[0].Id, "Same source, same title: the same fact, so what it was used for is kept.");
            Assert.AreEqual(1, now[0].TimesUsed);
            Assert.AreEqual("https://www.ravenfall.stream/wiki/Enchanting", now[0].SourceUrl);
            Assert.IsFalse(now.Any(x => (x.SourceUrl ?? "").Contains("fandom")));
        }

        [TestMethod]
        public void ARefreshThatFindsTheSamePages_WritesNothing_AndKeepsTheIds()
        {
            var store = Store();
            var pages = new[]
            {
                Page("The Tower", "Streams climb.\n\n## Floors\n\n" + Words(300) + "\n\n## Towns\n\n" + Words(300) + "\n"),
                Page("Vendor", "The vendor buys things.")
            };

            store.ReplaceFromWiki(Facts(pages));
            var ids = store.GetAll().OrderBy(x => x.Title).Select(x => x.Id).ToList();
            var file = Path.Combine(folder, "facts.json");
            var stamp = File.GetLastWriteTimeUtc(file);

            System.Threading.Thread.Sleep(30);
            store.ReplaceFromWiki(Facts(pages));

            CollectionAssert.AreEqual(ids, store.GetAll().OrderBy(x => x.Title).Select(x => x.Id).ToList());
            Assert.AreEqual(stamp, File.GetLastWriteTimeUtc(file));
        }

        [TestMethod]
        public void OneBadPage_DoesNotLoseTheOthers()
        {
            var problems = new List<string>();
            string Fill(string text) => text.Contains("{{boom}}") ? throw new InvalidOperationException("no item data") : text;

            var facts = WikiFacts.Generate(new[] { Page("Broken", "Text {{boom}}."), Page("Vendor", "The vendor buys things.") }, Fill, Released, problems);

            CollectionAssert.AreEqual(new[] { "Vendor" }, facts.Select(x => x.Title).ToList());
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains(problems[0], "Broken");
        }
    }
}
