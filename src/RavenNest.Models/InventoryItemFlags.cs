namespace RavenNest.Models
{
    /// <summary>
    ///     What an inventory stack's Flags mean (InventoryItem.Flags; unused before dual wielding, 2026-11-30).
    /// </summary>
    public static class InventoryItemFlags
    {
        /// <summary>
        ///     A one-handed melee weapon held in the off-hand (dual wielding, the game's docs/dual-wield-design.md). It
        ///     takes the shield's slot: a shield and an off-hand weapon are never worn together.
        /// </summary>
        public const int OffHand = 1;

        public static bool IsOffHand(int flags) => (flags & OffHand) != 0;

        /// <summary>The weapon types that can be held in the off-hand.</summary>
        public static bool CanBeOffHand(ItemType type) => type == ItemType.OneHandedSword || type == ItemType.OneHandedAxe;

        /// <summary>
        ///     The melee weapons that take both hands, and so the off-hand weapon off. A staff or a bow is a slot of
        ///     its own and leaves the melee hands as they are.
        /// </summary>
        public static bool IsTwoHanded(ItemType type) =>
            type == ItemType.TwoHandedSword || type == ItemType.TwoHandedAxe || type == ItemType.TwoHandedSpear;
    }
}
