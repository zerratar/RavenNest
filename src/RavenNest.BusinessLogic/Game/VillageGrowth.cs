using System;
using RavenNest.BusinessLogic.Data;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     How far a village grows: its level (to 999, like a skill), its huts (one every ten levels, up to
    ///     <see cref="MaxHouses"/>) and the milestones past 400 that pay the village and unlock a decor piece.
    /// </summary>
    /// <remarks>
    ///     The cap was 400 and 40 huts until 2026-12-13. A game client from before
    ///     <see cref="FirstClientWithMoreHouses"/> has exactly 40 hut plots in its scene and fails to load a village
    ///     sent more, so those clients are sent at most <see cref="OldClientMaxHouses"/>: everything else (the level,
    ///     the milestone pay) works for them as it is.
    /// </remarks>
    public static class VillageGrowth
    {
        public const int MaxHouses = 99;
        public const int OldClientMaxHouses = 40;

        /// <summary>The first game client that makes hut plots past the scene's 40 and knows the milestone decor.</summary>
        public static readonly Version FirstClientWithMoreHouses = new Version(0, 9, 8, 5);

        /// <summary>Huts a village's level gives (Patreon floors come on top, GameData.GetOrCreateVillageHouses).</summary>
        public static int HousesForLevel(int level) => Math.Clamp(level / 10, 0, MaxHouses);

        /// <summary>Does the game in this session know huts past 40 and the milestone decor?</summary>
        public static bool KnowsGrowth(GameData gameData, Guid sessionId)
        {
            var version = gameData.GetSessionState(sessionId)?.ClientVersion;
            return GameVersion.TryParse(version, out var parsed) && parsed >= FirstClientWithMoreHouses;
        }

        /// <summary>The most huts this session's game can show.</summary>
        public static int HouseLimitFor(GameData gameData, Guid sessionId) =>
            KnowsGrowth(gameData, sessionId) ? MaxHouses : OldClientMaxHouses;

        /// <summary>A milestone: what the village is paid, and the decor piece that unlocks at the level.</summary>
        public sealed class Milestone
        {
            public int Level { get; init; }
            public string Name { get; init; }
            public double Coins { get; init; }
            /// <summary>Wood, ore, fish and wheat, each.</summary>
            public double Resources { get; init; }
            /// <summary>The decor piece that unlocks at the level (VillageDecorManager.Pieces).</summary>
            public string Piece { get; init; }
        }

        public static readonly Milestone[] Milestones =
        {
            new Milestone { Level = 450, Name = "Bell tower", Coins = 25_000, Resources = 15_000, Piece = "bell_tower_01" },
            new Milestone { Level = 500, Name = "Grand fountain", Coins = 50_000, Resources = 25_000, Piece = "fountain_grand_01" },
            new Milestone { Level = 600, Name = "Village shrine", Coins = 75_000, Resources = 35_000, Piece = "shrine_01" },
            new Milestone { Level = 700, Name = "Village throne", Coins = 100_000, Resources = 50_000, Piece = "throne_01" },
            new Milestone { Level = 800, Name = "Great windmill", Coins = 150_000, Resources = 70_000, Piece = "windmill_01" },
            new Milestone { Level = 900, Name = "Great raven statue", Coins = 200_000, Resources = 100_000, Piece = "statue_raven_great_01" },
            new Milestone { Level = 999, Name = "Golden raven monument", Coins = 500_000, Resources = 250_000, Piece = "statue_raven_gold_great_01" },
        };

        public static Milestone MilestoneAt(int level)
        {
            foreach (var m in Milestones) if (m.Level == level) return m;
            return null;
        }

        /// <summary>The next milestone above <paramref name="level"/>, or null at the top.</summary>
        public static Milestone NextMilestone(int level)
        {
            foreach (var m in Milestones) if (m.Level > level) return m;
            return null;
        }

        /// <summary>Is this decor piece one of the milestone pieces (only for a game that has its model)?</summary>
        public static bool IsMilestonePiece(string key)
        {
            foreach (var m in Milestones) if (m.Piece == key) return true;
            return false;
        }

        /// <summary>Pays a milestone into the village's resources.</summary>
        public static void Pay(DataModels.Resources resources, Milestone milestone)
        {
            if (resources == null || milestone == null) return;
            resources.Coins += milestone.Coins;
            resources.Wood += milestone.Resources;
            resources.Ore += milestone.Resources;
            resources.Fish += milestone.Resources;
            resources.Wheat += milestone.Resources;
        }
    }
}
