using System;
using System.Collections.Generic;
using System.Linq;
using RavenNest.Combat;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>Daggers (the game's docs/daggers-design.md): the ids, the pair rule, the numbers against swords, level sync.</summary>
    public class DaggersTests
    {
        // the swords' power at the levels the table is about (the item list; aim is the same as power for every sword),
        // and the best two-hander's
        private static readonly (int Level, string Metal, int Sword, int TwoHanded)[] Ladder =
        {
            (200, "Lionsbane", 116, 173), (280, "Ether", 144, 216), (340, "Ancient", 178, 269), (400, "Atlarus", 220, 335),
            (500, "Elder Bronze", 330, 502), (750, "Elder Rune", 412, 628), (999, "Elder Atlarus", 547, 834),
        };

        // what the rest of the kit gives of melee power (Tower's best-gear table)
        private const int Other = 73;

        [Fact]
        public void TwentyEightDaggersWithFixedIds()
        {
            Assert.Equal(28, Daggers.All.Length);
            Assert.Equal(28, Daggers.All.Select(d => d.ItemId).Distinct().Count());
            Assert.Equal(14, Daggers.All.Count(d => d.Elder));
            // the id is made from the metal alone, the same in every database
            Assert.Equal(Daggers.ItemId("Elder Dragon"), Daggers.ItemId("elder dragon"));
            Assert.Equal(Daggers.ItemId("Bronze"), Daggers.All[0].ItemId);
            var bronze = Daggers.Get(Daggers.ItemId("Bronze"));
            Assert.Equal("Bronze Dagger", bronze.Name);
            Assert.Equal("Bronze Sword", bronze.SwordName);
            Assert.True(Daggers.IsDagger(Daggers.ItemId("Elder Atlarus")));
            Assert.False(Daggers.IsDagger(Guid.Empty));
            // never one of the other fixed ids
            foreach (var f in Fabled.All) Assert.False(Daggers.IsDagger(f.ItemId));
            foreach (var l in Legendary.All) Assert.False(Daggers.IsDagger(l.ItemId));
        }

        [Fact]
        public void TheElderMetalsUseTheirMetalsModel()
        {
            var d = Daggers.Get(Daggers.ItemId("Elder Phantom"));
            Assert.Equal("Character/Weapons/Daggers/Phantom Dagger", d.Prefab);
            Assert.Equal("Character/Weapons/Swords/Phantom Sword", d.SwordPrefab);
            Assert.Equal(14, Daggers.All.Select(x => x.Prefab).Distinct().Count());
        }

        [Fact]
        public void StatsFollowTheSword()
        {
            Assert.Equal(481, Daggers.Power(547, true));
            Assert.Equal(43, Daggers.Power(50, false));
            Assert.Equal(1, Daggers.Power(1, false));
            Assert.Equal(0, Daggers.Power(0, false));
            var dragon = GearStats.Parse(Daggers.ExtraStats("MELEE_POWER:61;MELEE_ACCURACY:61;FIRE_DAMAGE:25%"));
            Assert.Equal(0.25, dragon[GearStat.FireDamage], 6);
            Assert.Equal(Daggers.Speed, dragon[GearStat.AttackSpeed], 6);
            Assert.Equal(Daggers.Threat, dragon[GearStat.Threat], 6);
            Assert.Equal(0, dragon[GearStat.MeleePower]);
            var plain = GearStats.Parse(Daggers.ExtraStats(null));
            Assert.Equal(0, plain[GearStat.FireDamage]);
            Assert.Equal("THREAT:-10%;ATTACK_SPEED:7.5%", Daggers.ExtraStats(""));
            Assert.Equal("An Iron dagger: lighter blows than a sword, but quicker, and enemies mind it less. Best in pairs.", Daggers.Description("Iron"));
            Assert.StartsWith("A Bronze dagger", Daggers.Description("Bronze"));
        }

        /// <summary>The pair rule: the off-hand dagger's speed and threat count in full only beside a main-hand dagger.</summary>
        [Fact]
        public void TheCountTable()
        {
            Assert.Equal(0, Daggers.Count(false, false));
            Assert.Equal(0, Daggers.Count(false, true));
            Assert.Equal(1, Daggers.Count(true, false));
            Assert.Equal(2, Daggers.Count(true, true));
            Assert.True(Daggers.Pair(true, true));
            Assert.False(Daggers.Pair(false, true));

            var pair = Daggers.PairStats(true, true, 0.25);
            Assert.Equal(0.15, pair.Speed, 6);
            Assert.Equal(-0.20, pair.Threat, 6);
            var swordMain = Daggers.PairStats(false, true, 0.25);
            Assert.Equal(0.075 * 0.25, swordMain.Speed, 6);
            var daggerMain = Daggers.PairStats(true, false, 0.25);
            Assert.Equal(0.075, daggerMain.Speed, 6);

            // what an off-hand dagger adds beyond its share
            var offHand = GearStats.Parse(Daggers.ExtraStats(""));
            var sheet = new GearStats();
            sheet.Add(offHand, 0.25);
            Daggers.AddPairInFull(sheet, offHand, 0.25, true);
            Assert.Equal(0.075, sheet[GearStat.AttackSpeed], 6);
            Assert.Equal(-0.10, sheet[GearStat.Threat], 6);
            var beside = new GearStats();
            beside.Add(offHand, 0.25);
            Daggers.AddPairInFull(beside, offHand, 0.25, false);
            Assert.Equal(0.075 * 0.25, beside[GearStat.AttackSpeed], 6);
        }

        [Fact]
        public void ThreatHasAFloor()
        {
            Assert.Equal(0.5, CombatMath.MinThreatMultiplier, 6);
            Assert.Equal(0.8, CombatMath.ThreatMultiplier(2 * Daggers.Threat), 6);
            // a dagger pair, a full Nightfall set and Gentle Presence
            Assert.Equal(0.5, CombatMath.ThreatMultiplier(-0.2 - 0.08 - 0.4), 6);
            Assert.Equal(1.3, CombatMath.ThreatMultiplier(0.3), 6);
        }

        // a dual wielder's damage over time with everything learned (a quarter of the off-hand, Twin Strike's 7.5% more)
        // against the same enemy: the hit chance is the same (the aim is), so it is the max hit times the speed
        private static double PairDps(int level, int weapon, double speed, double otherSpeed)
        {
            var power = Other + weapon + (int)Math.Round(weapon * DualWield.MaxShare);
            var swings = Math.Min(CombatMath.MaxAttackSpeed, 1 + otherSpeed + DualWield.SpeedBonus + speed);
            return CombatMath.MaxHit(level, power) * swings * (1 + DualWield.MaxTwinStrike * DualWield.TwinStrikeBlow);
        }

        [Fact]
        public void APairOfDaggersIsLevelWithAPairOfSwords()
        {
            foreach (var (level, metal, sword, _) in Ladder)
            {
                var elder = metal.StartsWith("Elder");
                var dagger = Daggers.Power(sword, elder);
                foreach (var otherSpeed in new[] { 0.0, 0.23 })
                {
                    var ratio = PairDps(level, dagger, 2 * Daggers.Speed, otherSpeed) / PairDps(level, sword, 0, otherSpeed);
                    Assert.InRange(ratio, 0.97, 1.05);
                }
            }
        }

        /// <summary>Faster and lighter: a dagger's blow is under a sword's, which is under a two-hander's.</summary>
        [Fact]
        public void TheBlowOrder()
        {
            foreach (var (level, metal, sword, twoHanded) in Ladder)
            {
                var dagger = Daggers.Power(sword, metal.StartsWith("Elder"));
                var daggerPair = Other + dagger + (int)Math.Round(dagger * DualWield.MaxShare);
                var swordPair = Other + sword + (int)Math.Round(sword * DualWield.MaxShare);
                Assert.True(CombatMath.MaxHit(level, daggerPair) < CombatMath.MaxHit(level, swordPair));
                Assert.True(CombatMath.MaxHit(level, swordPair) < CombatMath.MaxHit(level, Other + twoHanded));
            }
        }

        /// <summary>
        ///     A sword with an off-hand dagger is not ahead of a sword pair: the off-hand dagger's speed counts at the
        ///     share beside a sword.
        /// </summary>
        [Fact]
        public void ASwordWithAnOffHandDaggerIsNoShortcut()
        {
            foreach (var (level, metal, sword, _) in Ladder)
            {
                var dagger = Daggers.Power(sword, metal.StartsWith("Elder"));
                var power = Other + sword + (int)Math.Round(dagger * DualWield.MaxShare);
                var mixed = CombatMath.MaxHit(level, power) * (1 + DualWield.SpeedBonus + Daggers.PairStats(false, true, DualWield.MaxShare).Speed);
                var swords = PairDps(level, sword, 0, 0) / (1 + DualWield.MaxTwinStrike * DualWield.TwinStrikeBlow);
                Assert.True(mixed <= swords * 1.005, metal + ": " + mixed / swords);
            }
        }

        /// <summary>Level sync keeps the speed, so the weapon part of the cap is a dagger's while daggers count.</summary>
        [Fact]
        public void LevelSyncCapsDaggersLower()
        {
            CombatSheet Sheet(double share, int daggers)
            {
                var s = new CombatSheet { OffHandShare = share, Daggers = daggers };
                s.Melee.Power = 100000; s.Melee.Accuracy = 100000;
                Tower.CapGear(s, 440);
                return s;
            }
            var swords = Sheet(DualWield.MaxShare, 0);
            var daggers = Sheet(DualWield.MaxShare, 2);
            Assert.Equal(73 + (int)Math.Round(343 * DualWield.SyncedPower(DualWield.MaxShare)), swords.Melee.Power);
            Assert.Equal(73 + (int)Math.Round(343 * DualWield.SyncedPower(DualWield.MaxShare) * Daggers.ElderPowerShare), daggers.Melee.Power);
            Assert.Equal(swords.Melee.Accuracy, daggers.Melee.Accuracy);
            // the best daggers of that level (two Atlarus Daggers) are not trimmed
            var atlarus = Daggers.Power(220, false);
            Assert.True(73 + atlarus + DualWield.Added(atlarus, 1) <= daggers.Melee.Power);
            // a dagger and a shield: the two-hander's cap, scaled
            var shield = Sheet(0, 1);
            Assert.Equal(73 + (int)Math.Round(343 * Daggers.ElderPowerShare), shield.Melee.Power);
            Assert.True(73 + atlarus <= shield.Melee.Power);
            // nothing changes for anyone without daggers
            Assert.Equal(416, Sheet(0, 0).Melee.Power);

            // synced, a veteran's pair of daggers is level with its pair of swords, not ahead by the speed
            var level = 440;
            var ratio = CombatMath.MaxHit(level, daggers.Melee.Power) * (1 + DualWield.SpeedBonus + 2 * Daggers.Speed)
                / (CombatMath.MaxHit(level, swords.Melee.Power) * (1 + DualWield.SpeedBonus));
            Assert.InRange(ratio, 0.97, 1.05);
        }

        [Fact]
        public void EquipBestKeepsTheSwordUnlessDaggersArePreferred()
        {
            // every metal: the dagger counts under its sword, and over it for those who prefer daggers
            foreach (var (level, metal, sword, _) in Ladder.Concat(new[] { (1, "Bronze", 7, 10), (70, "Rune", 50, 70), (90, "Dragon", 61, 84), (10, "Steel", 16, 22) }))
            {
                var info = Daggers.Get(Daggers.ItemId(metal));
                var power = Daggers.Power(sword, info.Elder);
                var classic = sword + power;
                Assert.True(Daggers.Score(info.ItemId, classic, power, false) < 2 * sword, metal);
                Assert.True(Daggers.Score(info.ItemId, classic, power, true) > 2 * sword, metal);
            }
            // not a dagger: what was passed in
            Assert.Equal(1094, Daggers.Score(Guid.NewGuid(), 1094, 547, true));
            Assert.True(Daggers.Prefers(3, false));
            Assert.False(Daggers.Prefers(2, false));
            Assert.True(Daggers.Prefers(0, true));
        }

        [Fact]
        public void PickIsTheBestPairAndDeterministic()
        {
            var rune = Daggers.ItemId("Rune");
            var dragon = Daggers.ItemId("Dragon");
            var steel = Daggers.ItemId("Steel");
            var owned = new List<Daggers.Owned>
            {
                new Daggers.Owned { ItemId = steel, Name = "Steel Dagger", Score = 30, Amount = 1 },
                new Daggers.Owned { ItemId = dragon, Name = "Dragon Dagger", Score = 120, Amount = 1 },
                new Daggers.Owned { ItemId = rune, Name = "Rune Dagger", Score = 99, Amount = 1 },
            };
            Daggers.Pick(owned, true, out var main, out var off);
            Assert.Equal(dragon, main);
            Assert.Equal(rune, off);
            Daggers.Pick(owned, false, out main, out off);
            Assert.Equal(dragon, main);
            Assert.Equal(Guid.Empty, off);
            // two stacks of one dagger are two of it
            owned.Add(new Daggers.Owned { ItemId = dragon, Name = "Dragon Dagger", Score = 120, Amount = 1 });
            Daggers.Pick(owned, true, out main, out off);
            Assert.Equal(dragon, main);
            Assert.Equal(dragon, off);
            // equal ones go by name, whatever order they come in
            var a = new Daggers.Owned { ItemId = Daggers.ItemId("Iron"), Name = "Iron Dagger", Score = 50, Amount = 1 };
            var b = new Daggers.Owned { ItemId = Daggers.ItemId("Black"), Name = "Black Dagger", Score = 50, Amount = 1 };
            Daggers.Pick(new[] { a, b }, true, out var m1, out var o1);
            Daggers.Pick(new[] { b, a }, true, out var m2, out var o2);
            Assert.Equal(m1, m2);
            Assert.Equal(o1, o2);
            Assert.Equal(b.ItemId, m1);
            Daggers.Pick(Array.Empty<Daggers.Owned>(), true, out main, out off);
            Assert.Equal(Guid.Empty, main);
        }
    }
}
