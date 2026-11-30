using System;

namespace RavenNest.Combat
{
    /// <summary>
    ///     Dual wielding (the owner, 2026-11-30; the game's docs/dual-wield-design.md): with Twin Blades learned
    ///     (SkillBuild.DualWield) a one-handed melee weapon may be held in the off-hand instead of a shield. Its power and
    ///     aim count at <see cref="Share"/>, swings are <see cref="SpeedBonus"/> faster, and Twin Strike gives a chance of
    ///     an off-hand blow with a swing. Shared by the game (it fights), the server and the website (the gear sheet).
    /// </summary>
    public static class DualWield
    {
        /// <summary>The share of the off-hand weapon's power and aim that counts with no Off-hand Mastery.</summary>
        public const double BaseShare = 0.5;

        /// <summary>The most of the off-hand weapon that ever counts.</summary>
        public const double MaxShare = 0.8;

        /// <summary>Swings are this much faster while dual wielding (added to attack speed).</summary>
        public const double SpeedBonus = 0.15;

        /// <summary>The share of the off-hand weapon that counts with <paramref name="mastery"/> (GearStat.OffHandShare).</summary>
        public static double Share(double mastery) => Math.Max(0, Math.Min(MaxShare, BaseShare + Math.Max(0, mastery)));

        /// <summary>What the off-hand adds to a weapon number (power or aim): its value at the share.</summary>
        public static int Added(int offHandValue, double mastery) => (int)Math.Round(Math.Max(0, offHandValue) * Share(mastery));

        /// <summary>The most Twin Strike can be (three ranks of 5%).</summary>
        public const double MaxTwinStrike = 0.15;

        /// <summary>Does a roll in [0, 1) land an off-hand blow with a swing.</summary>
        public static bool TwinStrikes(double chance, double roll) => roll < Math.Max(0, Math.Min(MaxTwinStrike, chance));
    }
}
