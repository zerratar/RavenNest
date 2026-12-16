using System;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// How seasonal tokens (Christmas, Halloween) are earned (2026-12-13). The owner asked for a middle ground: more than
    /// before, since a whole festival paid a dedicated player about 28 tokens and a 20-30 token pet took weeks, but not so
    /// much that everything already in the token shop turns cheap. Most of the rise comes from quests (a token for each
    /// day's seasonal quest), so it rewards playing on many days, not running raids nonstop.
    /// Raised once more on 2026-12-16 (a player on Discord could not see how to reach 150 before the shop closes): the
    /// quest pays 3 and the roll is 10%. Mostly the quest again: the players who run everything already hold hundreds.
    /// With the dungeon loot table's own tokens that is about 11% a win, so 16 wins and the quest give about 4.8 a day.
    /// </summary>
    public static class SeasonalTokens
    {
        /// <summary>
        /// The direct token roll per character in a dungeon (5% until 2026-12-13, 8% until 2026-12-16). A won break pays as
        /// a gate, so since 0.9.8 this is the raids' roll too.
        /// </summary>
        public const double DungeonRoll = 0.10;

        /// <summary>
        /// The roll for the rest of this winter festival, to make up for the days it paid less (the owner, 2026-12-16).
        /// A token comes on top of the normal loot while it runs, or every second win would have none.
        /// </summary>
        public const double BoostRoll = 0.50;

        /// <summary>When the boost is over: with the festival of 2026, the midnight (UTC) after January 6. Next year is back to <see cref="DungeonRoll"/>.</summary>
        public static readonly DateTime BoostEnds = new DateTime(2027, 1, 7, 0, 0, 0, DateTimeKind.Utc);

        public static bool IsBoosted(DateTime utc) => utc < BoostEnds;

        /// <summary>The token roll per character for a won raid or dungeon at a time.</summary>
        public static double Roll(DateTime utc) => IsBoosted(utc) ? BoostRoll : DungeonRoll;

        /// <summary>Each day's seasonal quest.</summary>
        public const int PerSeasonalQuest = 3;

        /// <summary>A festival chain's pouch of its event's tokens, once an account; 0 for other chains.</summary>
        public static int ForChain(string chainKey) => chainKey == "sleigh" ? 10 : 0;
    }
}
