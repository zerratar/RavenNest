using RavenNest.DataAnnotations;
using System;

namespace RavenNest.DataModels
{
    /// <summary>
    ///     What a player did for a clan in a week, with every character in it together (ClanQuestManager; the game's
    ///     docs/clan-quests-design.md). Plain counts, no points: what each is worth is decided when they are read.
    /// </summary>
    public partial class ClanActivity : Entity<ClanActivity>
    {
        [PersistentData] private Guid clanId;
        [PersistentData] private Guid userId;

        /// <summary>The ISO week it was done in, UTC: 2026-W52 (QuestManager.WeekOf).</summary>
        [PersistentData] private string week;

        /// <summary>Gathering rounds, one every ten seconds of it.</summary>
        [PersistentData] private long gathered;
        [PersistentData] private long defeated;

        /// <summary>Items crafted, cooked and brewed.</summary>
        [PersistentData] private long made;
        [PersistentData] private long raids;
        [PersistentData] private long dungeons;
        [PersistentData] private long towerBosses;

        /// <summary>The days of the week something was done on: bit 0 is Monday.</summary>
        [PersistentData] private int days;
    }
}
