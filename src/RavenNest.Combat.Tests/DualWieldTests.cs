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
            Assert.Equal(300, node.RequiredLevel);
        }

        [Fact]
        public void HalfTheOffHandCountsAndMasteryAddsUpToEightyPercent()
        {
            Assert.Equal(0.5, DualWield.Share(0), 6);
            Assert.Equal(50, DualWield.Added(100, 0));
            var build = new SkillBuild();
            build.Ranks["twin-blades"] = 1;
            build.Ranks["off-hand-mastery"] = 3;
            var mastery = build.Passives()[GearStat.OffHandShare];
            Assert.Equal(0.3, mastery, 6);
            Assert.Equal(0.8, DualWield.Share(mastery), 6);
            Assert.Equal(0.8, DualWield.Share(5), 6);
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
