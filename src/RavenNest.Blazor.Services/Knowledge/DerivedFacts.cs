using System;
using System.Collections.Generic;
using System.Linq;
using RavenNest.BusinessLogic;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     Facts generated from the code that decides them, at every startup.
    /// </summary>
    /// <remarks>
    ///     A lot of what players ask is written down nowhere except in a constant. The wiki has
    ///     thirty articles and six are stubs, so this fills a real gap.
    ///
    ///     <para>
    ///     Every number here is <em>read</em>, never copied. That is the whole point. A fact written
    ///     as text is a copy of a value, and when the value changes the copy does not, so the
    ///     assistant states the old number confidently with an authoritative looking source. Worse
    ///     than not knowing: "I do not know" sends somebody to ask a person, a wrong number does
    ///     not.
    ///     </para>
    ///
    ///     <para>
    ///     There is a second guarantee, and it is the best part. These reference the constants in
    ///     C#, so deleting or renaming one breaks the build. A derived fact cannot outlive the rule
    ///     it describes, and it fails at compile time rather than in front of a player. Nothing else
    ///     in the knowledge base has that property.
    ///     </para>
    /// </remarks>
    public static partial class DerivedFacts
    {
        /// <param name="towerRevealed">
        ///     The highest tower step the website shows (TowerManager.Revealed): nothing above it
        ///     becomes a fact, the same way nothing above it is on the tower page.
        /// </param>
        public static IReadOnlyList<Fact> Generate(GameData gameData, int towerRevealed = 1)
        {
            var facts = new List<Fact>
            {
                Make("How many characters can I have?",
                     "Each account can have " + PlayerManager.MaxCharacterCount + " active characters (patrons more: " +
                     PlayerManager.ActiveSlotsForTier(1) + " at Mithril and Rune, " + PlayerManager.ActiveSlotsForTier(3) +
                     " at Dragon and Abraxas, " + PlayerManager.ActiveSlotsForTier(5) + " at Phantom). More can be kept stored and " +
                     "swapped in on the characters page; only active ones can join a stream. They share the account's coins, " +
                     "but each has its own skills, inventory and clan rank. A character can be deleted there too: its things " +
                     "go to the stash and it can be restored for 7 days.",
                     "/characters", "characters", "account"),

                Make("What is the highest level?",
                     "Every skill goes up to level " + GameMath.MaxLevel + ".",
                     "/highscore", "skills", "levels"),

                Make("How long does a marketplace listing last?",
                     "A listing expires after " + (int)MarketplaceManager.ListingLifetime.TotalDays +
                     " days. When it expires the items go back to the seller; they are not lost.",
                     "/marketplace", "marketplace", "trading"),

                Make("What does the vendor charge, and what does it pay?",
                     "The vendor pays a fixed price for an item. Buying one back costs at least " +
                     GameMath.VendorBuyMultiplier + " times what it pays, and never less than " +
                     GameMath.MinimumVendorBuyPrice + " coins, so selling something to the vendor and " +
                     "buying it straight back always loses money.",
                     "/vendor", "vendor", "trading", "coins"),

                Make("What does auto join cost?",
                     "Joining dungeons automatically costs " + RavenNest.Combat.AutoJoinPrices.DungeonPerLevel +
                     " coins per combat level and raids " + RavenNest.Combat.AutoJoinPrices.RaidPerLevel + " per combat level, at most " +
                     PlayerManager.AutoJoinDungeonCost + " and " + PlayerManager.AutoJoinRaidCost + " coins (from combat level 500). " +
                     "All characters on an account pay from the same coins. Patrons get auto joins free: Mithril " +
                     AutoJoinSpending.PerkFor(1).FreeRaids + " raids and " + AutoJoinSpending.PerkFor(1).FreeDungeons +
                     " dungeons a day and " + AutoJoinSpending.PerkFor(1).DiscountPercent + "% off the rest, Rune " +
                     AutoJoinSpending.PerkFor(2).FreeRaids + " raids and " + AutoJoinSpending.PerkFor(2).FreeDungeons +
                     " dungeons a day and " + AutoJoinSpending.PerkFor(2).DiscountPercent + "% off the rest, and from Dragon up every " +
                     "auto join is free. Players can set a daily " +
                     "limit on what auto join may spend with !auto limit (for example !auto limit 50k) or on the website's dashboard.",
                     "/tiers", "coins", "dungeons", "raids"),

                Make("What does auto rest cost?",
                     "Resting automatically costs " + PlayerManager.AutoRestCostPerSecond +
                     " coins per second.",
                     "/how-to-play", "coins", "resting"),

                Make("Can I skip the enchanting cooldown?",
                     "Yes, for coins: " + PlayerManager.Enchanting_CooldownCoinsPerSecond +
                     " per second of cooldown remaining.",
                     "/clans", "enchanting", "coins", "clan"),

                Make("How do experience multipliers work?",
                     "A multiplier goes up to " + SessionManager.MaxPlayerExpMultiplier + "x. Each scroll " +
                     "adds " + SessionManager.ExpMultiplierMinutesPerScroll + " minutes, and an event runs " +
                     "for up to " + SessionManager.ExpMultiplierLastTimeMinutes + " minutes.",
                     "/tiers", "experience", "multiplier", "scrolls"),
            };

            facts.AddRange(SkillList());
            facts.AddRange(ClanBankAllowances());

            var items = ItemCounts(gameData);
            if (items != null) facts.Add(items);

            // What the website's guides show, from the same lists they read.
            facts.AddRange(SkillTreeFacts());
            facts.AddRange(TowerFacts(towerRevealed, TowerManager.ExpOfHighestFloor(gameData)));
            facts.AddRange(PetFacts(gameData));
            facts.AddRange(PatronFacts());

            return facts;
        }

        /// <summary>
        ///     The skills, from the list the character pages already walk by reflection.
        /// </summary>
        /// <remarks>
        ///     The best kind of derived fact: the fact is the query. A skill added to the game
        ///     appears here without anybody remembering to add it, because nothing here enumerates
        ///     them by hand.
        /// </remarks>
        private static IEnumerable<Fact> SkillList()
        {
            var names = new RavenNest.BusinessLogic.Extended.SkillsExtended()
                .AsList()
                .Select(x => x.Name)
                .ToList();

            if (names.Count == 0) yield break;

            yield return Make("What skills are there?",
                "There are " + names.Count + " skills: " + string.Join(", ", names) + ".",
                "/highscore", "skills");
        }

        /// <summary>
        ///     What each clan rank may take out of the clan bank by default.
        /// </summary>
        /// <remarks>
        ///     The defaults, not any one clan's settings, because a fact is shared by everybody who
        ///     asks and a clan's own limits are that clan's business. The assistant reads a specific
        ///     clan's allowance from a tool instead.
        /// </remarks>
        private static IEnumerable<Fact> ClanBankAllowances()
        {
            yield return Make("How much can I take out of the clan bank?",
                "By default it depends on your rank: Inactive and Recruit cannot withdraw at all, " +
                "Member can take " + ClanBankDefaults.ForRoleLevel(2) + " items a day, and Officer and above " +
                ClanBankDefaults.ForRoleLevel(3) + ". Anyone in the clan can deposit. The clan's owner is " +
                "never limited, and can change any of these. Soulbound items cannot go in at all.",
                "/clan/stash", "clan", "bank", "stash");
        }

        private static Fact ItemCounts(GameData gameData)
        {
            var items = gameData?.GetItems();
            if (items == null || items.Count == 0) return null;

            return Make("How many items are there in the game?",
                "There are " + items.Count + " items. You can search them on the items page, and the " +
                "assistant can look one up for you.",
                "/items", "items");
        }

        /// <param name="page">The page of the site an answer can link to, such as "/tower".</param>
        private static Fact Make(string title, string body, string page, params string[] tags)
        {
            return new Fact
            {
                Title = title,
                Body = body,
                Tags = tags.ToList(),
                Source = FactSource.Derived,
                Status = FactStatus.Published,
                SourceUrl = FactLinks.Page(page)
            };
        }

        private static string Percent(double share) =>
            (share * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }
}
