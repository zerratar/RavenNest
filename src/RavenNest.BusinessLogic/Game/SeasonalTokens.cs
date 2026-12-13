namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// How seasonal tokens (Christmas, Halloween) are earned (2026-12-13). The owner asked for a middle ground: more than
    /// before, since a whole festival paid a dedicated player about 28 tokens and a 20-30 token pet took weeks, but not so
    /// much that everything already in the token shop turns cheap. Most of the rise comes from quests (a token for each
    /// day's seasonal quest), so it rewards playing on many days, not running raids nonstop.
    /// About 2.2 tokens a day for 8 dungeons and 8 raids with the daily quest (was 0.76), about 1.3 for 2 and 2 (was 0.19).
    /// </summary>
    public static class SeasonalTokens
    {
        /// <summary>The direct token roll per character in a dungeon (was 5%).</summary>
        public const double DungeonRoll = 0.08;

        /// <summary>The direct token roll per character in a raid (was 2.5%).</summary>
        public const double RaidRoll = 0.05;

        /// <summary>Each day's seasonal quest.</summary>
        public const int PerSeasonalQuest = 1;

        /// <summary>A festival chain's pouch of its event's tokens, once an account; 0 for other chains.</summary>
        public static int ForChain(string chainKey) => chainKey == "sleigh" ? 10 : 0;
    }
}
