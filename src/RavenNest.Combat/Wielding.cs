namespace RavenNest.Combat
{
    /// <summary>
    ///     Which worn weapons count for the style a player fights with: only the ones in their hands. A bow counts for
    ///     Ranged, a staff for Magic and Healing, the melee weapons, the off-hand weapon and the shield for Melee (a shield
    ///     not beside a two-handed melee weapon). Armor, jewelry and everything else always count.
    ///     Before v0.9.8.2a every worn weapon's gems and stats counted for every style: Diamonds in a bow and a staff gave
    ///     a melee fighter crits (Luan on Discord, 2026-12-03). The game and the website both use this.
    /// </summary>
    public static class Wielding
    {
        // RavenNest.Models.ItemType (this library has no reference to it)
        private const int TwoHandedSword = 1, OneHandedSword = 2, TwoHandedAxe = 3, OneHandedAxe = 4,
            TwoHandedStaff = 5, TwoHandedBow = 6, TwoHandedSpear = 7, Shield = 13;

        /// <summary>Does a worn item count for this style.</summary>
        /// <param name="itemType">RavenNest.Models.ItemType.</param>
        /// <param name="offHand">Worn in the off-hand (dual wielding).</param>
        /// <param name="holdsTwoHandedMelee">A two-handed sword, axe or spear is worn: no shield beside it.</param>
        public static bool Counts(int itemType, bool offHand, AttackStyle style, bool holdsTwoHandedMelee)
        {
            if (itemType == Shield) return style == AttackStyle.Melee && !holdsTwoHandedMelee;
            if (offHand) return style == AttackStyle.Melee;
            switch (itemType)
            {
                case TwoHandedBow: return style == AttackStyle.Ranged;
                case TwoHandedStaff: return style == AttackStyle.Magic || style == AttackStyle.Healing;
                case TwoHandedSword:
                case OneHandedSword:
                case TwoHandedAxe:
                case OneHandedAxe:
                case TwoHandedSpear:
                    return style == AttackStyle.Melee;
                default: return true;
            }
        }

        /// <summary>
        ///     A weapon held in both hands: the two-handed sword, axe and spear, the staff and the bow. It has twice the
        ///     gem sockets (<see cref="Gems.Sockets(int, GemSlot, int)"/>), as many as a one-handed weapon and an off-hand
        ///     weapon or a shield together.
        /// </summary>
        public static bool TakesBothHands(int itemType) =>
            itemType == TwoHandedSword || itemType == TwoHandedAxe || itemType == TwoHandedSpear || itemType == TwoHandedStaff || itemType == TwoHandedBow;
    }
}
