using System;
using System.Linq;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>Event pets and the shop's windows (the game's docs/event-cosmetics-and-pets-design.md, 2026-12-13).</summary>
    public class EventPetsTests
    {
        [Fact]
        public void Rarity_raises_the_numbers_a_little()
        {
            Assert.Equal(1.0, BattlePets.RarityMultiplier(PetRarity.Common));
            Assert.Equal(1.08, BattlePets.RarityMultiplier(PetRarity.Epic), 6);
            Assert.Equal(1.15, BattlePets.RarityMultiplier(PetRarity.Legendary), 6);

            var common = BattlePets.GetSpecies("red-dragon").Copy();
            var legendary = common.Copy();
            legendary.Rarity = PetRarity.Legendary;
            var a = common.Sheet(200, 2);
            var b = legendary.Sheet(200, 2);
            Assert.True(b.MaxHealth > a.MaxHealth);
            Assert.True(b.Melee.DamageLevel > a.Melee.DamageLevel);
            // about 15% more, never a different pet
            Assert.InRange(b.Melee.DamageLevel / (double)a.Melee.DamageLevel, 1.12, 1.18);
            Assert.Equal(a.ThreatMultiplier, b.ThreatMultiplier);
        }

        [Fact]
        public void The_winter_pets_are_whole()
        {
            var ginger = BattlePets.GetSpecies("companion-gingerbread");
            var frost = BattlePets.GetSpecies("companion-frostwing");
            Assert.NotNull(ginger);
            Assert.NotNull(frost);

            Assert.Equal(PetRarity.Epic, ginger.Rarity);
            Assert.Equal(PetRole.Healer, ginger.Role);
            Assert.Equal(Element.Fire, ginger.Element);
            Assert.Equal(PetStrike.Bolt, ginger.Strike);
            Assert.Equal("fresh-batch", ginger.Signature);
            // Fresh Batch in place of Lick Wounds
            Assert.Contains("fresh-batch", ginger.Skills);
            Assert.DoesNotContain("lick-wounds", ginger.Skills);
            Assert.Equal(3, ginger.StageModels.Length);

            Assert.Equal(PetRarity.Legendary, frost.Rarity);
            Assert.Equal(PetRole.Damage, frost.Role);
            Assert.Equal(Element.Ice, frost.Element);
            Assert.Equal(PetStrike.Bite, frost.Strike);
            Assert.Equal("winters-breath", frost.Signature);
            Assert.Contains("winters-breath", frost.SkillsAt(1, 0).Select(s => s.Id));

            Assert.Equal(new[] { "companion-gingerbread", "companion-frostwing" }, BattlePets.EventPets.Select(s => s.Id).ToArray());
            Assert.All(BattlePets.EventPets, s => Assert.Equal(Seasons.Christmas, s.Event));
            Assert.Equal("companion-gingerbread", BattlePets.SpeciesForItem("Pets/Christmas/Gingerbread Man")?.Id);
            Assert.Equal("companion-frostwing", BattlePets.SpeciesForItem("Pets/Christmas/Frostwing")?.Id);
            // nobody else has a signature skill
            foreach (var s in BattlePets.Species.Where(x => !x.IsRare))
            {
                Assert.DoesNotContain("fresh-batch", s.Skills);
                Assert.DoesNotContain("winters-breath", s.Skills);
            }
        }

        [Fact]
        public void Signature_skills_say_what_they_do()
        {
            var batch = BattlePets.GetSkill("fresh-batch");
            Assert.Equal(10, batch.Active.Cooldown);
            Assert.Equal(1.8, batch.Active.Effects[0].Amount);
            Assert.Equal(SkillEffectKind.HealOverTime, batch.Active.Effects[1].Kind);

            var breath = BattlePets.GetSkill("winters-breath");
            Assert.Equal(SkillTargeting.Cone, breath.Active.Targeting);
            var slow = breath.Active.Effects.Single(e => e.Kind == SkillEffectKind.AttackSpeed);
            Assert.Equal(-0.15, slow.AmountOn(false), 6);
            Assert.Equal(-0.08, slow.AmountOn(true), 6);
            Assert.Contains("on bosses", SkillTexts.Active(breath.Active));
            Assert.DoesNotContain("+-", SkillTexts.Active(breath.Active));
        }

        [Fact]
        public void Shop_windows_cross_new_year()
        {
            DateTime At(int y, int m, int d) => new DateTime(y, m, d, 12, 0, 0, DateTimeKind.Utc);

            Assert.True(Seasons.IsWindowOpen(null, At(2026, 6, 1)));
            Assert.True(Seasons.IsWindowOpen("season:christmas", At(2026, 12, 13)));
            Assert.True(Seasons.IsWindowOpen("season:christmas", At(2027, 1, 6)));
            Assert.False(Seasons.IsWindowOpen("season:christmas", At(2027, 1, 7)));
            Assert.False(Seasons.IsWindowOpen("season:christmas", At(2026, 11, 30)));
            Assert.False(Seasons.IsWindowOpen("season:nosuchthing", At(2026, 12, 13)));
            Assert.Equal("christmas", Seasons.FromWindow(" Season:Christmas "));

            // every year, over New Year
            Assert.True(Seasons.IsWindowOpen("0-12-01=>0-01-06", At(2026, 12, 25)));
            Assert.True(Seasons.IsWindowOpen("0-12-01=>0-01-06", At(2027, 1, 2)));
            Assert.False(Seasons.IsWindowOpen("0-12-01=>0-01-06", At(2027, 1, 7)));
            Assert.False(Seasons.IsWindowOpen("0-12-01=>0-01-06", At(2026, 7, 1)));
            // within a year
            Assert.True(Seasons.IsWindowOpen("0-10-01=>0-11-05", At(2026, 10, 20)));
            Assert.False(Seasons.IsWindowOpen("0-10-01=>0-11-05", At(2026, 11, 6)));
            // with years: a moment to a moment, both days included
            Assert.True(Seasons.IsWindowOpen("2026-12-01=>2027-01-06", At(2027, 1, 6)));
            Assert.False(Seasons.IsWindowOpen("2026-12-01=>2027-01-06", At(2027, 1, 7)));
            Assert.False(Seasons.IsWindowOpen("2026-12-01=>2027-01-06", At(2026, 11, 30)));
            // one date: up to that day
            Assert.True(Seasons.IsWindowOpen("2026-12-31", At(2026, 12, 31)));
            Assert.False(Seasons.IsWindowOpen("2026-12-31", At(2027, 1, 1)));
        }

        [Fact]
        public void Seasons_tell_their_dates()
        {
            Assert.True(Seasons.IsRunning(Seasons.Halloween, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.Equal(("December 1", "January 6"), Seasons.Dates(Seasons.Christmas));
            Assert.Equal("winter festival", Seasons.Name(Seasons.Christmas));

            Assert.True(Seasons.NextRun(Seasons.Christmas, new DateTime(2027, 1, 3, 0, 0, 0, DateTimeKind.Utc), out var start, out var end));
            Assert.Equal(new DateTime(2026, 12, 1), start.Date);
            Assert.Equal(new DateTime(2027, 1, 7), end.Date);
            Assert.True(Seasons.NextRun(Seasons.Christmas, new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc), out start, out end));
            Assert.Equal(new DateTime(2027, 12, 1), start.Date);
            Assert.Equal(new DateTime(2028, 1, 7), end.Date);
        }
    }
}
