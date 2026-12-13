namespace RavenNest.BusinessLogic.Net
{
    public class VillageLevelUp
    {
        public int LevelDelta { get; set; }
        public int Level { get; set; }
        public long Experience { get; set; }
        public int HouseSlots { get; set; }
        /// <summary>The milestones reached in this level up (VillageGrowth.Milestones), null for none.</summary>
        public VillageMilestoneReached[] Milestones { get; set; }
    }

    /// <summary>A village milestone past 400: what the village was paid and the decor piece it can now build.</summary>
    public class VillageMilestoneReached
    {
        public int Level { get; set; }
        public string Name { get; set; }
        public long Coins { get; set; }
        /// <summary>Wood, ore, fish and wheat, each.</summary>
        public long Resources { get; set; }
        public string Piece { get; set; }
    }
}
