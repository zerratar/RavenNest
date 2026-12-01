using System;
using System.Linq;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>
    ///     The balance review of 2026-12-01 (the game's docs/balance-review-2026-12.md, after Luan's feedback): the trees
    ///     open sooner, the late levels earn more points, a maxed skill masters its ending, melee closes gaps, the area
    ///     skills are nearer each other, and a Legendary is found at 666 and grows with its wearer.
    /// </summary>
    public class BalanceReviewTests
    {
        private static Func<CombatSkill, int> All(int level) => _ => level;

        [Fact]
        public void The_tiers_open_at_1_60_180_350_and_the_endings_at_500()
        {
            Assert.Equal(new[] { 1, 60, 180, 350, 500 }, SkillTrees.TierLevels);
            var build = new SkillBuild();
            foreach (var id in new[] { "sharp-edge", "keen-eye", "deadly", "swift", "flurry", "expose-weakness", "precision-strikes" })
            {
                var node = SkillTrees.Get(id);
                for (var r = 0; r < node.MaxRank; r++) Assert.Null(build.Raise(id, All(499), 400));
            }
            // an ending at 500, not before
            Assert.Contains("needs Attack 500", build.CanRaise("first-blood", All(499), 400));
            Assert.Null(build.CanRaise("first-blood", All(500), 400));
        }

        [Fact]
        public void The_late_levels_earn_a_point_every_25()
        {
            Assert.Equal(100, SkillTrees.EarnedPoints(1000));
            Assert.Equal(101, SkillTrees.EarnedPoints(1025));
            // four skills trained and four at a third: a first tree by 250, about two thirds of one more every 250 levels
            int Typical(int level) => SkillTrees.EarnedPoints(level * 4 + level / 3 * 4);
            Assert.Equal(113, Typical(250));
            Assert.Equal(166, Typical(500));
            Assert.Equal(220, Typical(750));
            Assert.Equal(273, Typical(999));
            Assert.Equal(379, SkillTrees.EarnedPoints(8 * 999));
            // still nobody fills every tree
            Assert.True(SkillTrees.TotalCost > SkillTrees.EarnedPoints(8 * 999) * 2);
        }

        [Fact]
        public void A_maxed_skill_masters_its_ending()
        {
            var build = SkillBuild.Parse("colossus:1");
            var colossus = GearStats.Parse(SkillTrees.Get("colossus").Passive);
            var bonus = colossus[GearStat.MeleePowerBonus];
            Assert.True(bonus > 0);

            // without levels, and below 999 in the tree's skill: the ending as it is
            Assert.Equal(bonus, build.Passives()[GearStat.MeleePowerBonus], 6);
            Assert.Equal(bonus, build.Passives(false, All(998))[GearStat.MeleePowerBonus], 6);
            Assert.False(build.Mastered(SkillTree.Might, All(998)));
            // at 999: a quarter more of every number of it
            Assert.True(build.Mastered(SkillTree.Might, All(999)));
            Assert.Equal(bonus * 1.25, build.Passives(false, All(999))[GearStat.MeleePowerBonus], 6);
            // the skill that counts is the tree's own (Might: Strength)
            Func<CombatSkill, int> attackOnly = s => s == CombatSkill.Attack ? 999 : 500;
            Assert.Equal(bonus, build.Passives(false, attackOnly)[GearStat.MeleePowerBonus], 6);
            // and only the ending: a passive below it is not raised
            var plain = SkillBuild.Parse("brute-force:5");
            Assert.Equal(plain.Passives()[GearStat.MeleePowerBonus], plain.Passives(false, All(999))[GearStat.MeleePowerBonus], 6);
            Assert.False(plain.Mastered(SkillTree.Might, All(999)));
        }

        [Fact]
        public void Charge_and_lunge_close_the_gap()
        {
            foreach (var id in new[] { "charge", "lunge" })
            {
                var node = SkillTrees.Get(id);
                Assert.NotNull(node);
                Assert.True(node.GapCloser);
                Assert.Equal(1, node.Tier);
                Assert.Equal(60, node.RequiredLevel);
                Assert.False(node.IsActive); // it takes no loadout slot
                Assert.False(string.IsNullOrEmpty(node.Description));
            }
            Assert.Equal(SkillTree.Might, SkillTrees.Get("charge").Tree);
            Assert.Equal(SkillTree.Precision, SkillTrees.Get("lunge").Tree);
            Assert.False(new SkillBuild().GapCloser);
            Assert.True(SkillBuild.Parse("lunge:1").GapCloser);
            Assert.True(SkillBuild.Parse("charge:1").GapCloser);
            Assert.True(SkillTrees.GapCloserRange > SkillTrees.GapCloserMinimum);
            // learned from the tree's first nodes
            var build = new SkillBuild();
            Assert.Contains("first", build.CanRaise("lunge", All(999), 100));
            Assert.Null(build.Raise("keen-eye", All(999), 100));
            Assert.Null(build.Raise("lunge", All(999), 100));
        }

        [Fact]
        public void The_area_skills_are_nearer_each_other()
        {
            ActiveSkill A(string id) => SkillTrees.Get(id).Active;
            // a fighter and an archer reach as many with their first area skill as a mage, at a whole blow
            Assert.Equal(5, A("cleave").MaxTargets);
            Assert.Equal(1.0, A("cleave").Effects[0].Amount, 6);
            Assert.Equal(5, A("multishot").MaxTargets);
            Assert.Equal(1.0, A("multishot").Effects[0].Amount, 6);
            Assert.Equal(4, A("fireball").MaxTargets);
            Assert.Equal(4, A("chain-lightning").MaxTargets);
            Assert.Equal(1.0, A("toxic-cloud").Effects[0].Amount, 6);
            Assert.Equal(10, A("whirlwind").Cooldown, 6);
            Assert.Equal(1.3, A("whirlwind").Effects[0].Amount, 6);
            Assert.Equal(18, A("arrow-rain").Cooldown, 6);
            // the Attack tree has an area skill of its own now
            var sweep = SkillTrees.Get("sweeping-strike");
            Assert.Equal(SkillTree.Precision, sweep.Tree);
            Assert.True(sweep.IsActive);
            Assert.Equal(5, sweep.Active.MaxTargets);
            Assert.Equal(SkillGear.MeleeWeapon, sweep.Active.Needs);
            // the trees changed: everyone who had spent points gets a free respec
            Assert.Equal(2, SkillTrees.Version);
        }

        [Fact]
        public void The_endings_second_pass()
        {
            // (the game's docs/balance-review-2026-12.md, section 10) the bow's three endings are stronger: an archer
            // has one damage tree where a fighter has two, and with them stood a tenth under a mage everywhere
            GearStats Of(string id) => GearStats.Parse(SkillTrees.Get(id).Passive);
            Assert.Equal(0.16, Of("deadeye")[GearStat.RangedPowerBonus], 6);
            Assert.Equal(0.20, Of("deadeye")[GearStat.ArmorPenetration], 6);
            Assert.Equal(0.60, Of("clean-kill")[GearStat.HealthyDamage], 6);
            Assert.Equal(0.40, Of("clean-kill")[GearStat.CritDamage], 6);
            Assert.Equal(1.50, Of("volley")[GearStat.Volley], 6);
            // a mastered Deadeye with Piercing Shot stays within the most armor a blow can ignore
            Assert.True(0.20 * (1 + SkillTrees.MasteryBonus) + 0.5 <= CombatMath.MaxArmorPenetration + 1e-9);
            // every third shot's second arrow is the shot and a half
            var state = new PathState();
            var archer = new CombatSheet { IsPlayer = true };
            Of("volley").ApplyExtras(archer, null);
            var target = new object();
            PathBlow blow = default;
            for (var i = 0; i < PathRules.VolleyEvery; i++)
                blow = PathRules.After(state, archer, AttackStyle.Ranged, target, new AttackResult { Hit = true, Total = 100 }, true, i);
            Assert.Equal(150, blow.Second);
            // Wildfire's burns: twice as strong, not two and a half times (it ran away in packs at the top)
            Assert.Equal(1.00, Of("wildfire")[GearStat.BurnBonus], 6);
            Assert.Equal(1.00, Of("wildfire")[GearStat.BurnSpread], 6);
            // Perfect Form a little up: it was the best of its three nowhere
            Assert.Equal(0.05, Of("perfect-form")[GearStat.CritChance], 6);
            Assert.Equal(0.25, Of("perfect-form")[GearStat.CritDamage], 6);
        }

        [Fact]
        public void The_attack_tree_has_its_own_area_skills()
        {
            // (section 11) alone the tree did 0.6 of Might in packs: its one area skill came at tier 1, and it had
            // nothing beside Whirlwind
            var sweep = SkillTrees.Get("sweeping-strike");
            Assert.Equal(0, sweep.Tier);
            Assert.Empty(sweep.Requires);
            Assert.Equal(1, sweep.RequiredLevel);
            // every damage tree opens with an area skill
            foreach (var tree in new[] { SkillTree.Might, SkillTree.Precision, SkillTree.Marksman, SkillTree.Elements })
                Assert.Contains(SkillTrees.Of(tree), n => n.Tier == 0 && n.IsActive && n.Active.MaxTargets > 1);

            var cuts = SkillTrees.Get("thousand-cuts");
            Assert.Equal(SkillTree.Precision, cuts.Tree);
            Assert.Equal(2, cuts.Tier);
            Assert.Equal(8, cuts.Active.MaxTargets);
            Assert.Equal(SkillTargeting.Around, cuts.Active.Targeting);
            Assert.Equal(SkillGear.MeleeWeapon, cuts.Active.Needs);
            Assert.Equal(0.5, cuts.Active.Effects[0].ArmorIgnored, 6);
            // lighter than Whirlwind, and on fewer
            var whirl = SkillTrees.Get("whirlwind").Active;
            Assert.True(cuts.Active.Effects[0].Amount < whirl.Effects[0].Amount);
            Assert.True(cuts.Active.MaxTargets < whirl.MaxTargets);
            Assert.True(cuts.Active.Cooldown >= whirl.Cooldown);
            // with Precision Strikes it stays within the most armor a blow can ignore
            Assert.True(0.5 + 0.15 <= CombatMath.MaxArmorPenetration + 1e-9);
            // learned from the tier below
            var build = new SkillBuild();
            Assert.NotNull(build.CanRaise("thousand-cuts", All(999), 100));
            Assert.Null(build.Raise("sharp-edge", All(999), 100));
            Assert.Null(build.Raise("deadly", All(999), 100));
            Assert.Null(build.Raise("thousand-cuts", All(999), 100));

            // Flurry: three hits at 0.8 (0.6 before: less over a plain swing than Crushing Blow gave by half)
            var flurry = SkillTrees.Get("flurry").Active.Effects[0];
            Assert.Equal(3, flurry.Hits);
            Assert.Equal(0.8, flurry.Amount, 6);
        }

        [Fact]
        public void A_legendary_is_found_at_666_and_grows_with_its_wearer()
        {
            Assert.Equal(666, Legendary.RequiredLevel);
            Assert.True(Legendary.Qualifies(666, Legendary.TowerStep, true, false));
            Assert.False(Legendary.Qualifies(665, Legendary.TowerStep, true, false));

            Assert.Equal(0.70, Legendary.LevelScale(666), 6);
            Assert.Equal(0.70, Legendary.LevelScale(1), 6);
            Assert.Equal(1.0, Legendary.LevelScale(950), 6);
            Assert.Equal(1.0, Legendary.LevelScale(999), 6);
            Assert.InRange(Legendary.LevelScale(808), 0.84, 0.86);
            for (var level = 667; level <= 950; level++) Assert.True(Legendary.LevelScale(level) >= Legendary.LevelScale(level - 1));

            // nobody who wore one at 950 or more loses anything, at any rank
            for (var rank = 1; rank <= Legendary.MaxRank; rank++)
            {
                Assert.Equal(Legendary.AtRank(880, rank), Legendary.AtRank(880, rank, 950));
                Assert.Equal(Legendary.AtRank(880, rank), Legendary.AtRank(880, rank, 999));
                Assert.True(Legendary.AtRank(880, rank, 666) < Legendary.AtRank(880, rank, 800));
            }
            Assert.Equal(616, Legendary.AtRank(880, 1, 666));
            Assert.Equal(0, Legendary.AtRank(0, 3, 700)); // a number the item does not have stays none
        }
    }
}
