using System;

namespace RavenNest.Combat
{
    /// <summary>
    ///     What an auto join to a raid or a dungeon costs a character (v0.9.8, the owner's call 2026-12-02): coins per
    ///     combat level up to a cap, so a new player pays little and from combat level 500 everyone pays the cap. It was
    ///     5,000 for a dungeon and 3,000 for a raid at every level: in the week of 2026-11-24 a character under combat
    ///     level 100 paid a median of 27,000 coins a day to auto join. The server charges it (PlayerManager.AutoJoin,
    ///     with the Patreon perks of AutoJoinSpending on top) and the game says it in chat.
    /// </summary>
    public static class AutoJoinPrices
    {
        public const int DungeonPerLevel = 5;
        public const int RaidPerLevel = 3;
        public const int DungeonMax = 2500;
        public const int RaidMax = 1500;

        public static int Price(int combatLevel, bool raid) =>
            raid ? Math.Min(RaidMax, RaidPerLevel * Math.Max(1, combatLevel)) : Math.Min(DungeonMax, DungeonPerLevel * Math.Max(1, combatLevel));
    }
}
