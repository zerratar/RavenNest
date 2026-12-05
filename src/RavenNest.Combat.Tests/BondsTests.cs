using System;
using System.Collections.Generic;
using Xunit;

namespace RavenNest.Combat.Tests
{
    public class BondsTests
    {
        private static readonly Guid Mace = Legendary.ItemId("hellhorn-mace");
        private static readonly Guid Bulwark = Legendary.ItemId("spiked-bulwark");

        [Fact]
        public void Hellfire_bastion_is_the_mace_and_the_bulwark()
        {
            var bond = Bonds.GetByKey("hellfire-bastion");
            Assert.NotNull(bond);
            Assert.Same(bond, Bonds.Of(Mace));
            Assert.Same(bond, Bonds.Of(Bulwark));
            Assert.Null(Bonds.Of(Legendary.ItemId("soulreaver")));
            Assert.Equal(Bulwark, bond.Other(Mace));
            Assert.Equal("Hellhorn Mace", bond.OtherName(Bulwark));
            // both pieces are Legendaries, each with a power of its own
            Assert.True(Legendary.IsLegendary(bond.First));
            Assert.True(Legendary.IsLegendary(bond.Second));
        }

        [Fact]
        public void Eclipse_is_dawnbrand_and_duskbrand()
        {
            var dawn = Legendary.ItemId("dawnbrand");
            var dusk = Legendary.ItemId("duskbrand");
            var bond = Bonds.GetByKey("eclipse");
            Assert.NotNull(bond);
            Assert.Same(bond, Bonds.Of(dawn));
            Assert.Same(bond, Bonds.Of(dusk));
            Assert.Equal(dusk, bond.Other(dawn));
            Assert.True(Legendary.IsLegendary(bond.First) && Legendary.IsLegendary(bond.Second));
            var one = Bonds.Values(BondPower.Eclipse, 1);
            var five = Bonds.Values(BondPower.Eclipse, 5);
            Assert.Equal(0.6, one.BurstShare, 3);
            Assert.Equal(1.0, five.BurstShare, 3);
            Assert.Equal(8, one.EclipseEvery);
            Assert.Equal(4, one.BurstRadius, 3);
            Assert.Equal(3, one.BothSeconds, 3);
            Assert.Equal(60, Bonds.Burst(one, 100));
            Assert.DoesNotContain("—", Bonds.Describe(BondPower.Eclipse, 3));
        }

        [Fact]
        public void Eclipse_alternates_and_every_eighth_hit_is_the_eclipse()
        {
            var v = Bonds.Values(BondPower.Eclipse, 1);
            var state = new EclipseState();
            var blows = new List<EclipseBlow>();
            for (var i = 0; i < 8; ++i)
            {
                Assert.Equal(i == 7, Bonds.EclipseNext(state, v));
                blows.Add(Bonds.EclipseHit(state, v, now: i * 0.5));
            }
            Assert.Equal(new[] { EclipseBlow.Dawn, EclipseBlow.Dusk, EclipseBlow.Dawn, EclipseBlow.Dusk, EclipseBlow.Dawn, EclipseBlow.Dusk, EclipseBlow.Dawn, EclipseBlow.Eclipse }, blows.ToArray());
            // the afterglow: both powers for three seconds, then the alternation again
            Assert.Equal(EclipseBlow.Both, Bonds.EclipseHit(state, v, 4.0));
            Assert.Equal(EclipseBlow.Both, Bonds.EclipseHit(state, v, 6.4));
            Assert.Equal(EclipseBlow.Dawn, Bonds.EclipseHit(state, v, 7.0));
        }

        [Fact]
        public void A_bond_wakes_only_with_both_pieces_worn()
        {
            var other = Guid.NewGuid();
            Assert.Empty(Bonds.AwakeAmong(new HashSet<Guid> { Mace, other }));
            Assert.Empty(Bonds.AwakeAmong(new HashSet<Guid> { Bulwark }));
            Assert.Empty(Bonds.AwakeAmong(null));
            var awake = Bonds.AwakeAmong(new HashSet<Guid> { other, Bulwark, Mace });
            Assert.Single(awake);
            Assert.Equal("Hellfire Bastion", awake[0].Name);
        }

        [Fact]
        public void A_bond_is_as_strong_as_its_less_awakened_piece()
        {
            Assert.Equal(1, Bonds.Rank(1, 5));
            Assert.Equal(3, Bonds.Rank(4, 3));
            Assert.Equal(5, Bonds.Rank(5, 5));
            // a piece with no ranks does not hold it back
            Assert.Equal(4, Bonds.Rank(0, 4));
            Assert.Equal(5, Bonds.Rank(0, 0));
            Assert.Equal(5, Bonds.Rank(9, 7));
        }

        [Fact]
        public void Hellfire_bastion_grows_with_the_rank()
        {
            var one = Bonds.Values(BondPower.HellfireBastion, 1);
            var five = Bonds.Values(BondPower.HellfireBastion, 5);
            Assert.Equal(0.5, one.BurnShare, 3);
            Assert.Equal(1.0, five.BurnShare, 3);
            Assert.Equal(0.06, one.FearChance, 3);
            Assert.Equal(0.10, five.FearChance, 3);
            Assert.True(Bonds.Values(BondPower.HellfireBastion, 3).FearChance > one.FearChance);

            Assert.Equal(50, Bonds.Burn(one, 100));
            Assert.Equal(100, Bonds.Burn(five, 100));
            Assert.Equal(0, Bonds.Burn(five, 0));
            Assert.Equal(1, Bonds.Burn(one, 1));
        }

        [Fact]
        public void Bosses_shrug_the_fear_off()
        {
            var v = Bonds.Values(BondPower.HellfireBastion, 5);
            Assert.True(Bonds.Feared(v, false, 0.05));
            Assert.False(Bonds.Feared(v, false, 0.10));
            Assert.False(Bonds.Feared(v, true, 0.0));
        }

        [Fact]
        public void The_honest_edge_is_the_two_fabled_axes()
        {
            var gold = Fabled.ItemId(Fabled.GoldenAxe);
            var silver = Fabled.ItemId(Fabled.SilverAxe);
            Assert.NotEqual(gold, silver);
            Assert.True(Fabled.IsFabled(gold));
            Assert.False(Fabled.IsFabled(Mace));
            Assert.False(Legendary.IsLegendary(gold));
            var bond = Bonds.Of(gold);
            Assert.NotNull(bond);
            Assert.Equal("honest-edge", bond.Key);
            Assert.Same(bond, Bonds.Of(silver));

            // one axe alone brings no luck; both do, and it does not add to another bond's
            Assert.Equal(0, Bonds.LootLuck(new HashSet<Guid> { gold }));
            Assert.Equal(0.10, Bonds.LootLuck(new HashSet<Guid> { gold, silver }), 3);
            Assert.Equal(0, Bonds.LootLuck(new HashSet<Guid> { Mace, Bulwark }));
            Assert.Equal(0.10, Bonds.Values(BondPower.HonestEdge, 1).WoodcuttingExp, 3);
            // its pieces have no ranks, so it is whole from the start
            Assert.Equal(Legendary.MaxRank, Bonds.Rank(0, 0));
        }

        [Fact]
        public void Every_bond_has_its_texts()
        {
            foreach (var bond in Bonds.All)
            {
                Assert.False(string.IsNullOrEmpty(bond.Name));
                Assert.StartsWith("#", bond.Color);
                Assert.NotEqual(bond.First, bond.Second);
                for (var rank = 1; rank <= Legendary.MaxRank; rank++)
                {
                    var text = Bonds.Describe(bond.Power, rank);
                    Assert.False(string.IsNullOrEmpty(text));
                    Assert.DoesNotContain("—", text);
                    Assert.DoesNotContain("–", text);
                }
                Assert.Equal("Bond with the " + bond.SecondName + ": " + bond.Name, Bonds.Title(bond, bond.First));
            }
        }
    }
}
