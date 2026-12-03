using RavenNest.Combat;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>v0.9.8.2a (Luan on Discord, 2026-12-03): only what is in the hands counts, and two-handers have twice the sockets.</summary>
    public class WieldingTests
    {
        // RavenNest.Models.ItemType
        private const int TwoHandedSword = 1, OneHandedSword = 2, TwoHandedAxe = 3, OneHandedAxe = 4, Staff = 5, Bow = 6, Spear = 7, Chest = 9, Shield = 13, Ring = 16;

        [Fact]
        public void OnlyTheWeaponsInTheHandsCount()
        {
            // melee: the melee weapons, the off-hand and the shield; not the bow or the staff
            Assert.True(Wielding.Counts(OneHandedSword, false, AttackStyle.Melee, false));
            Assert.True(Wielding.Counts(OneHandedAxe, true, AttackStyle.Melee, false));
            Assert.True(Wielding.Counts(Shield, false, AttackStyle.Melee, false));
            Assert.False(Wielding.Counts(Bow, false, AttackStyle.Melee, false));
            Assert.False(Wielding.Counts(Staff, false, AttackStyle.Melee, false));
            // a shield beside a two-handed melee weapon never counts
            Assert.True(Wielding.Counts(TwoHandedSword, false, AttackStyle.Melee, true));
            Assert.False(Wielding.Counts(Shield, false, AttackStyle.Melee, true));

            // ranged: the bow alone
            Assert.True(Wielding.Counts(Bow, false, AttackStyle.Ranged, false));
            foreach (var t in new[] { TwoHandedSword, OneHandedSword, TwoHandedAxe, OneHandedAxe, Spear, Staff, Shield })
                Assert.False(Wielding.Counts(t, false, AttackStyle.Ranged, false));
            Assert.False(Wielding.Counts(OneHandedSword, true, AttackStyle.Ranged, false));

            // magic and healing: the staff alone
            foreach (var style in new[] { AttackStyle.Magic, AttackStyle.Healing })
            {
                Assert.True(Wielding.Counts(Staff, false, style, false));
                Assert.False(Wielding.Counts(Bow, false, style, false));
                Assert.False(Wielding.Counts(OneHandedSword, false, style, false));
                Assert.False(Wielding.Counts(OneHandedSword, true, style, false));
                Assert.False(Wielding.Counts(Shield, false, style, false));
            }

            // armor and jewelry always
            foreach (var style in new[] { AttackStyle.Melee, AttackStyle.Ranged, AttackStyle.Magic, AttackStyle.Healing })
            {
                Assert.True(Wielding.Counts(Chest, false, style, true));
                Assert.True(Wielding.Counts(Ring, false, style, true));
            }
        }

        [Fact]
        public void TwoHandersHaveTwiceTheSockets()
        {
            foreach (var t in new[] { TwoHandedSword, TwoHandedAxe, Spear, Staff, Bow })
            {
                Assert.Equal(0, Gems.Sockets(24, GemSlot.Weapon, t));
                Assert.Equal(2, Gems.Sockets(25, GemSlot.Weapon, t));
                Assert.Equal(4, Gems.Sockets(150, GemSlot.Weapon, t));
                Assert.Equal(6, Gems.Sockets(400, GemSlot.Weapon, t));
            }
            Assert.Equal(3, Gems.Sockets(400, GemSlot.Weapon, OneHandedSword));
            Assert.Equal(3, Gems.Sockets(400, GemSlot.Armor, Shield));
            Assert.Equal(1, Gems.Sockets(999, GemSlot.Jewellery, Ring));
            // even: a two-hander has what a one-hander and a shield or off-hand weapon have together
            Assert.Equal(Gems.Sockets(400, GemSlot.Weapon, OneHandedSword) + Gems.Sockets(400, GemSlot.Armor, Shield), Gems.Sockets(400, GemSlot.Weapon, Bow));
        }

        [Fact]
        public void TwoHandedLegendariesStopAtSixWithStrongerGems()
        {
            for (var rank = 1; rank <= 5; ++rank)
            {
                Assert.Equal(Legendary.MaxSockets, Legendary.Sockets(rank, TwoHandedSword));
                Assert.Equal(Legendary.Sockets(rank), Legendary.Sockets(rank, OneHandedAxe));
                Assert.Equal(1.0, Legendary.SocketScale(rank, OneHandedAxe));
                Assert.Equal(1.0, Legendary.SocketScale(rank, Shield));
                Assert.True(Legendary.Sockets(rank, Shield) <= Legendary.MaxSockets);
                // six gems give what the 6, 7 or 8 sockets it would have had give
                Assert.Equal(Legendary.Sockets(rank) + 3, Legendary.MaxSockets * Legendary.SocketScale(rank, Bow), 6);
            }
            Assert.Equal(1.0, Legendary.SocketScale(2, Staff));
            Assert.Equal(7 / 6.0, Legendary.SocketScale(3, Staff), 6);
            Assert.Equal(8 / 6.0, Legendary.SocketScale(5, Bow), 6);
        }

        [Fact]
        public void EverySocketOfABoostedItemIsTheSame()
        {
            var diamond = Gems.ItemId(GemKind.Diamond, GemTier.Perfect).ToString();
            var one = Gems.Bonus(GemKind.Diamond, GemTier.Perfect, GemSlot.Weapon)[GearStat.CritChance];
            var scale = Legendary.SocketScale(5, TwoHandedSword);
            // where the gem sits does not matter
            Assert.Equal(Gems.SocketBonus(diamond, GemSlot.Weapon, scale)[GearStat.CritChance], Gems.SocketBonus(",,," + diamond, GemSlot.Weapon, scale)[GearStat.CritChance], 9);
            var six = string.Join(",", System.Linq.Enumerable.Repeat(diamond, 6));
            Assert.Equal(8 * one, Gems.SocketBonus(six, GemSlot.Weapon, scale)[GearStat.CritChance], 6);
            Assert.Equal(6 * one, Gems.SocketBonus(six, GemSlot.Weapon)[GearStat.CritChance], 6);
            Assert.Equal("+6.7% Crit Chance", Gems.Describe(GemKind.Diamond, GemTier.Perfect, GemSlot.Weapon, scale));
        }
    }
}
