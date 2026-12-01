using System;

namespace RavenNest.Combat
{
    /// <summary>
    ///     Dual wielding (the owner, 2026-11-30; the game's docs/dual-wield-design.md): with Twin Blades learned
    ///     (SkillBuild.DualWield) a one-handed melee weapon may be held in the off-hand instead of a shield. Its power and
    ///     aim count at <see cref="Share"/>, swings are <see cref="SpeedBonus"/> faster, and Twin Strike gives a chance of
    ///     an off-hand blow with a swing. Shared by the game (it fights), the server and the website (the gear sheet).
    ///     <para>
    ///     The numbers are the owner's rule of 2026-12-01 (the game's docs/balance-review-2026-12.md, section 12): with
    ///     everything learned a dual wielder deals about a two-hander's damage over time, in faster and lighter blows.
    ///     A blow stays under a two-hander's (the best one-handed weapon with a quarter of a second is 725 power, the
    ///     best two-hander 854); the speed and Twin Strike make it up.
    ///     </para>
    /// </summary>
    public static class DualWield
    {
        /// <summary>The share of the off-hand weapon's power and aim that counts with no Off-hand Mastery.</summary>
        public const double BaseShare = 0.10;

        /// <summary>The most of the off-hand weapon that ever counts.</summary>
        public const double MaxShare = 0.25;

        /// <summary>Swings are this much faster while dual wielding (added to attack speed).</summary>
        public const double SpeedBonus = 0.25;

        /// <summary>The share of the off-hand weapon that counts with <paramref name="mastery"/> (GearStat.OffHandShare).</summary>
        public static double Share(double mastery) => Math.Max(0, Math.Min(MaxShare, BaseShare + Math.Max(0, mastery)));

        /// <summary>What the off-hand adds to a weapon number (power or aim): its value at the share.</summary>
        public static int Added(int offHandValue, double mastery) => (int)Math.Round(Math.Max(0, offHandValue) * Share(mastery));

        /// <summary>
        ///     A one-handed weapon's power and aim beside a two-hander's of the same level: 0.68 to 0.71 and 0.73 to
        ///     0.77 in the item list from level 120 up (dual wielding opens at 180); the upper ends, so a dual wielder
        ///     at a floor's own level is never trimmed.
        /// </summary>
        public const double OneHandedPower = 0.71, OneHandedAim = 0.77;

        /// <summary>
        ///     Level sync (Tower.CapGear): the share of the best two-hander's power a dual wielder's two weapons count
        ///     up to. The sync's cap is the best two-hander of the level; without this a veteran synced down would hit
        ///     as hard with two swords as with a two-hander and keep the speed.
        /// </summary>
        public static double SyncedPower(double share) => Math.Min(1, OneHandedPower * (1 + Math.Max(0, Math.Min(MaxShare, share))));

        /// <summary>The same for aim.</summary>
        public static double SyncedAim(double share) => Math.Min(1, OneHandedAim * (1 + Math.Max(0, Math.Min(MaxShare, share))));

        /// <summary>The most Twin Strike can be (three ranks of 5%).</summary>
        public const double MaxTwinStrike = 0.15;

        /// <summary>Twin Strike's off-hand blow: this share of the swing's own blow (not the off-hand's share: that is small on purpose).</summary>
        public const double TwinStrikeBlow = 0.5;

        /// <summary>Does a roll in [0, 1) land an off-hand blow with a swing.</summary>
        public static bool TwinStrikes(double chance, double roll) => roll < Math.Max(0, Math.Min(MaxTwinStrike, chance));
    }
}
