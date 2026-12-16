using System;

namespace RavenNest.Models
{
    /// <summary>What the players of a stream have on !auto use, as its game reports it (POST api/players/auto-use).</summary>
    public class AutoUseReport
    {
        public AutoUseEntry[] Entries { get; set; }
    }

    /// <summary>One item a character uses by itself: the raid or dungeon scroll, or a potion, food or ferry scroll.</summary>
    public class AutoUseEntry
    {
        public Guid CharacterId { get; set; }

        /// <summary>0 = raid scrolls, 1 = dungeon scrolls, 2 = the item in <see cref="ItemId"/>.</summary>
        public int Kind { get; set; }
        public Guid ItemId { get; set; }
        public int Used { get; set; }
        public int Limit { get; set; }
    }
}
