using RavenNest.Combat;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>Dual wielding (the game's docs/dual-wield-design.md): the unlock, the off-hand share, Twin Strike.</summary>
    public class DualWieldTests
    {
        [Fact]
        public void TwinBladesUnlocksIt()
        {
            var build = new SkillBuild();
            Assert.False(build.DualWield);
            build.Ranks["twin-blades"] = 1;
            Assert.True(build.DualWield);
            var node = SkillTrees.Get("twin-blades");
            Assert.Equal(SkillTree.Precision, node.Tree);
            Assert.Equal(180, node.RequiredLevel);
        }

        [Fact]
        public void ATenthOfTheOffHandCountsAndMasteryAddsUpToAQuarter()
        {
            Assert.Equal(0.10, DualWield.Share(0), 6);
            Assert.Equal(10, DualWield.Added(100, 0));
            var build = new SkillBuild();
            build.Ranks["twin-blades"] = 1;
            build.Ranks["off-hand-mastery"] = 3;
            var mastery = build.Passives()[GearStat.OffHandShare];
            Assert.Equal(0.15, mastery, 6);
            Assert.Equal(0.25, DualWield.Share(mastery), 6);
            Assert.Equal(0.25, DualWield.Share(5), 6);
        }

        /// <summary>
        ///     The owner's rule (2026-12-01): a dual wielder's blow is lighter than a two-hander's and its swings are
        ///     faster. The best one-handed weapon has 580 power, the best two-hander 854.
        /// </summary>
        [Fact]
        public void ADualWieldersBlowIsLighterThanATwoHandersAndFaster()
        {
            Assert.True(580 + DualWield.Added(580, 1) < 854);
            Assert.True(DualWield.SpeedBonus >= 0.2);
            Assert.Equal(0.5, DualWield.TwinStrikeBlow, 6);
        }

        /// <summary>
        ///     Level sync caps melee power at the best two-hander of the level. A dual wielder is capped at what two
        ///     one-handed weapons of that level give, or a veteran synced down would hit like a two-hander and keep
        ///     the speed (measured on tower part 11: a quarter more damage than with a two-hander).
        /// </summary>
        [Fact]
        public void LevelSyncCapsADualWieldersWeaponsUnderATwoHanders()
        {
            var two = new CombatSheet();
            two.Melee.Power = 100000; two.Melee.Accuracy = 100000;
            var dual = new CombatSheet { OffHandShare = DualWield.MaxShare };
            dual.Melee.Power = 100000; dual.Melee.Accuracy = 100000;
            Tower.CapGear(two, 440);
            Tower.CapGear(dual, 440);
            Assert.Equal(416, two.Melee.Power);
            Assert.Equal(73 + (int)System.Math.Round(343 * DualWield.OneHandedPower * 1.25), dual.Melee.Power);
            Assert.True(dual.Melee.Power < two.Melee.Power);
            Assert.True(dual.Melee.Accuracy <= two.Melee.Accuracy);
            // the best one-handed weapons of that level (two Atlarus Axes, 233 power) are not trimmed
            Assert.True(73 + 233 + DualWield.Added(233, 1) <= dual.Melee.Power);
            // fewer ranks of Off-hand Mastery, a lower cap
            var fresh = new CombatSheet { OffHandShare = DualWield.BaseShare };
            fresh.Melee.Power = 100000;
            Tower.CapGear(fresh, 440);
            Assert.True(fresh.Melee.Power < dual.Melee.Power);
            Assert.True(73 + 233 + DualWield.Added(233, 0) <= fresh.Melee.Power);
        }

        [Fact]
        public void TwinStrikeIsAChanceUpToFifteenPercent()
        {
            var build = new SkillBuild();
            build.Ranks["twin-strike"] = 3;
            var chance = build.Passives()[GearStat.TwinStrike];
            Assert.Equal(0.15, chance, 6);
            Assert.True(DualWield.TwinStrikes(chance, 0.14));
            Assert.False(DualWield.TwinStrikes(chance, 0.15));
            Assert.False(DualWield.TwinStrikes(0.9, 0.2));
        }
    }
}
