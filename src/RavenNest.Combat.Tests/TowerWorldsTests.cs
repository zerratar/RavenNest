using System;
using System.Collections.Generic;
using System.Linq;
using RavenNest.Combat;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>
    ///     The tower as worlds (the game's docs/tower-worlds-proposal.md section 12): floors and parts over the server's
    ///     plain steps, a part's objectives by kind, and scaling by pressure.
    /// </summary>
    public class TowerWorldsTests
    {
        // ---- floors and parts ------------------------------------------------------------------------------------

        [Fact]
        public void EveryStepIsAPartOfOneFloorAndMapsBack()
        {
            var seen = 0;
            for (var floor = 1; floor <= Tower.FloorCount; ++floor)
            {
                var parts = Tower.PartsIn(floor);
                Assert.True(parts > 0);
                for (var part = 1; part <= parts; ++part)
                {
                    var step = Tower.StepOf(floor, part);
                    Assert.True(step > 0);
                    Assert.Equal(floor, Tower.FloorOf(step));
                    Assert.Equal(part, Tower.PartOf(step));
                    Assert.NotNull(Tower.Get(step));
                    Assert.Equal(floor, Tower.Get(step).Floor);
                    Assert.Equal(part, Tower.Get(step).Part);
                    seen++;
                }
                Assert.Equal(Tower.StepOf(floor, 1), Tower.FirstStep(floor));
                Assert.Equal(Tower.StepOf(floor, parts), Tower.LastStep(floor));
            }
            // the steps run through the floors without a gap
            Assert.Equal(Tower.TopFloor, seen);
            for (var step = 1; step <= Tower.TopFloor; ++step) Assert.Equal(step, Tower.Get(step).Number);
        }

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(7, 1, 7)]
        [InlineData(10, 1, 10)]
        [InlineData(11, 2, 1)]
        [InlineData(14, 2, 4)]
        [InlineData(21, 3, 1)]
        [InlineData(30, 3, 10)]
        public void TodaysStepsMapStraightAcross(int step, int floor, int part)
        {
            Assert.Equal(floor, Tower.FloorOf(step));
            Assert.Equal(part, Tower.PartOf(step));
            Assert.Equal(step, Tower.StepOf(floor, part));
            Assert.Equal("Floor " + floor + ", part " + part, Tower.Label(step));
            Assert.Equal(floor + "-" + part, Tower.Short(step));
        }

        [Fact]
        public void WhatDoesNotExistIsZeroOrEmpty()
        {
            Assert.Equal(0, Tower.FloorOf(0));
            Assert.Equal(0, Tower.FloorOf(Tower.TopFloor + 1));
            Assert.Equal(0, Tower.PartOf(Tower.TopFloor + 1));
            Assert.Equal(0, Tower.StepOf(1, 0));
            Assert.Equal(0, Tower.StepOf(1, Tower.PartsIn(1) + 1));
            Assert.Equal(0, Tower.StepOf(Tower.FloorCount + 1, 1));
            Assert.Equal(0, Tower.PartsIn(0));
            Assert.Equal("", Tower.Short(0));
            // a stream that has cleared everything stands past the top: its label is the top's
            Assert.Equal(Tower.Label(Tower.TopFloor), Tower.Label(Tower.TopFloor + 1));
        }

        [Fact]
        public void TheLastPartOfAFloorIsItsFloorBossAndEveryOtherAMiniBoss()
        {
            foreach (var band in Tower.Bands)
            {
                for (var step = band.FirstFloor; step <= band.LastFloor; ++step)
                    Assert.Equal(step == band.LastFloor, Tower.IsFloorBoss(step));
            }
            Assert.True(Tower.Get(10).IsFloorBoss);
            Assert.True(Tower.Get(20).IsFloorBoss);
            Assert.True(Tower.Get(30).IsFloorBoss);
            Assert.False(Tower.Get(9).IsFloorBoss);
            Assert.False(Tower.IsFloorBoss(0));
            Assert.False(Tower.IsFloorBoss(Tower.TopFloor + 1));
        }

        [Fact]
        public void TheLatestPartOfAFloorIsTheStreamsOwnOrTheFloorsLast()
        {
            Assert.Equal(14, Tower.LatestStep(2, 14)); // its own floor: its part
            Assert.Equal(10, Tower.LatestStep(1, 14)); // a floor below: its last part
            Assert.Equal(0, Tower.LatestStep(3, 14));  // a floor above: not reached
            Assert.Equal(30, Tower.LatestStep(3, 31)); // everything cleared: the top
            Assert.Equal(0, Tower.FloorsCleared(9));
            Assert.Equal(1, Tower.FloorsCleared(10));
            Assert.Equal(1, Tower.FloorsCleared(19));
            Assert.Equal(3, Tower.FloorsCleared(30));
        }

        [Theory]
        [InlineData("2-4", 2, 4)]
        [InlineData("2 4", 2, 4)]
        [InlineData("floor 2 part 4", 2, 4)]
        [InlineData("Floor 2, Part 4", 2, 4)]
        [InlineData("floor 2 4", 2, 4)]
        [InlineData("part 4 floor 2", 2, 4)]
        [InlineData("floor 2", 2, 0)]
        [InlineData("part 7", 0, 7)]
        [InlineData("7", 0, 7)]
        public void PlacesAreReadTheWaysChatTypesThem(string text, int floor, int part)
        {
            Assert.True(Tower.TryParsePlace(text, out var f, out var p));
            Assert.Equal(floor, f);
            Assert.Equal(part, p);
        }

        [Theory]
        [InlineData("")]
        [InlineData("boss")]
        [InlineData("floor")]
        [InlineData("0")]
        [InlineData("1-2-3")]
        [InlineData("2-x")]
        public void WhatIsNotAPlaceIsRefused(string text)
        {
            Assert.False(Tower.TryParsePlace(text, out _, out _));
        }

        // ---- the last hit and the chest --------------------------------------------------------------------------

        [Fact]
        public void TheLastHitGoesToWhoeverStruckAsTheBossFellAndATieIsShared()
        {
            var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid(); var d = Guid.NewGuid();
            var outsider = Guid.NewGuid();
            var group = new[] { a, b, c, d };

            Assert.Equal(new[] { a }, Tower.LastHits(new[] { a }, group));
            // blows that landed together share it, the killing blow first, each once
            Assert.Equal(new[] { b, a }, Tower.LastHits(new[] { b, a, b }, group));
            // someone who was not in the attempt (another session, a made-up id) never gets it, and does not use up a place
            Assert.Equal(new[] { c }, Tower.LastHits(new[] { outsider, Guid.Empty, c }, group));
            // no more than three share one blow
            Assert.Equal(new[] { a, b, c }, Tower.LastHits(new[] { a, b, c, d }, group));
            Assert.Equal(new[] { a }, Tower.LastHits(new[] { a, b, c, d }, group, 1));
            // nobody valid: nobody
            Assert.Empty(Tower.LastHits(null, group));
            Assert.Empty(Tower.LastHits(new Guid[0], group));
            Assert.Empty(Tower.LastHits(new[] { outsider }, group));
            Assert.Empty(Tower.LastHits(new[] { a }, null));
            Assert.Empty(Tower.LastHits(new[] { a }, new Guid[0]));
        }

        [Fact]
        public void AFloorBossAndEveryFifthPartGiveTwoItems()
        {
            Assert.Equal(1, Tower.ChestItems(1));
            Assert.Equal(2, Tower.ChestItems(5));
            Assert.Equal(1, Tower.ChestItems(9));
            Assert.Equal(2, Tower.ChestItems(10));
            Assert.Equal(2, Tower.ChestItems(15));
            Assert.Equal(2, Tower.ChestItems(30));
            Assert.Equal(1, Tower.ChestItems(0));
            foreach (var band in Tower.Bands) Assert.Equal(2, Tower.ChestItems(band.LastFloor));
        }

        // ---- objectives ------------------------------------------------------------------------------------------

        [Fact]
        public void EveryPartHasCountedObjectivesAndItsGuardianLast()
        {
            foreach (var part in Tower.Floors)
            {
                Assert.True(part.Objectives.Length >= 2, part.Label);
                var guardian = part.Objectives[part.Objectives.Length - 1];
                Assert.Equal(TowerObjectiveKind.Guardian, guardian.Kind);
                Assert.Equal(Tower.GuardianId, guardian.Id);
                Assert.Equal(part.Boss.Id, guardian.Target);
                Assert.False(guardian.Counted);
                Assert.Equal(1, part.Objectives.Count(q => q.Kind == TowerObjectiveKind.Guardian));
                Assert.Contains(part.Objectives, q => q.Kind == TowerObjectiveKind.Kill);
                // ids are unique in a part, every text is there, and only every fifth part asks for the gates' sigils
                Assert.Equal(part.Objectives.Length, part.Objectives.Select(q => q.Id).Distinct().Count());
                foreach (var q in part.Objectives)
                {
                    Assert.False(string.IsNullOrWhiteSpace(q.Text), part.Label + " " + q.Id);
                    Assert.True(q.Amount > 0, part.Label + " " + q.Id);
                    if (q.Kind == TowerObjectiveKind.GateItem) Assert.True(Tower.AsksForGateItems(part.Number), part.Label);
                    Assert.DoesNotContain("—", q.Text + q.Story);
                    Assert.DoesNotContain("–", q.Text + q.Story);
                    if (q.Kind == TowerObjectiveKind.Kill) Assert.Contains(part.Enemies, e => e.Id == q.Target);
                    if (q.Kind == TowerObjectiveKind.Gather) Assert.NotEmpty(q.Skills);
                    if (q.Npc != null)
                    {
                        // the one who asks lives in the floor's town
                        var town = Tower.TownFor(part.Number);
                        Assert.Contains(town.People, n => n.Key == q.Npc);
                    }
                }
            }
        }

        [Fact]
        public void EveryFloorHasAFewGatherAndFindParts()
        {
            foreach (var band in Tower.Bands)
            {
                var parts = Tower.Floors.Where(p => p.Floor == band.Number).ToList();
                Assert.True(parts.Count(p => p.Objectives.Any(q => q.Kind == TowerObjectiveKind.Gather)) >= 2, band.Name);
                Assert.True(parts.Count(p => p.Objectives.Any(q => q.Kind == TowerObjectiveKind.Find)) >= 2, band.Name);
                // and some parts stay the simplest case: kills and the guardian
                Assert.Contains(parts, p => p.Objectives.All(q => q.Kind == TowerObjectiveKind.Kill || q.Kind == TowerObjectiveKind.Guardian));
            }
        }

        private static TowerFloorDefinition PartWith(TowerObjectiveKind kind) =>
            Tower.Floors.First(p => p.Objectives.Any(q => q.Kind == kind));

        [Fact]
        public void ProgressKeepsEveryCountedObjectiveAndCapsItsCount()
        {
            var part = PartWith(TowerObjectiveKind.Gather);
            var empty = Tower.ParseProgress(part, null);
            Assert.Equal(part.Objectives.Count(q => q.Counted), empty.Count);
            Assert.DoesNotContain(Tower.GuardianId, empty.Keys);
            Assert.False(Tower.ObjectivesDone(part, empty));

            var kill = part.Objectives.First(q => q.Kind == TowerObjectiveKind.Kill);
            var read = Tower.ParseProgress(part, kill.Id + ":" + (kill.Amount + 500) + ";nonsense:4;guardian:1;broken");
            Assert.Equal(kill.Amount, read[kill.Id]);
            Assert.DoesNotContain("nonsense", read.Keys);
            Assert.DoesNotContain(Tower.GuardianId, read.Keys);

            var full = Tower.ParseProgress(part, string.Join(";", part.Objectives.Where(q => q.Counted).Select(q => q.Id + ":" + q.Amount)));
            Assert.True(Tower.ObjectivesDone(part, full));
            Assert.Equal(full, Tower.ParseProgress(part, Tower.FormatProgress(full)));
        }

        [Fact]
        public void AReportCountsKillsByKindEveryKillForGatheringAndOneFindAtATime()
        {
            var part = Tower.Floors.First(p => p.Objectives.Any(q => q.Kind == TowerObjectiveKind.Gather));
            var kill = part.Objectives.First(q => q.Kind == TowerObjectiveKind.Kill);
            var gather = part.Objectives.First(q => q.Kind == TowerObjectiveKind.Gather);
            var progress = Tower.ParseProgress(part, null);

            Assert.True(Tower.AddReport(part, progress, Tower.ParseCounts(kill.Id + ":3;" + Tower.AllKills + ":7"), 500));
            Assert.Equal(3, progress[kill.Id]);
            Assert.Equal(7, progress[gather.Id]); // what the monsters carried: nobody is stuck without gatherers

            // a report's count is capped, and nothing passes its amount
            Assert.True(Tower.AddReport(part, progress, Tower.ParseCounts(kill.Id + ":100000"), 5));
            Assert.Equal(8, progress[kill.Id]);
            Assert.True(Tower.AddReport(part, progress, Tower.ParseCounts(kill.Id + ":100000"), 100000));
            Assert.Equal(kill.Amount, progress[kill.Id]);
            Assert.False(Tower.AddReport(part, progress, Tower.ParseCounts(kill.Id + ":1"), 500));
            Assert.False(Tower.AddReport(part, progress, Tower.ParseCounts("unknown:5;" + Tower.GuardianId + ":1"), 500));

            var finds = PartWith(TowerObjectiveKind.Find);
            var find = finds.Objectives.First(q => q.Kind == TowerObjectiveKind.Find);
            var found = Tower.ParseProgress(finds, null);
            Assert.True(Tower.AddReport(finds, found, Tower.ParseCounts(find.Id + ":5"), 500));
            Assert.Equal(1, found[find.Id]); // hidden things are found one at a time
            // kills do not find things
            Assert.False(Tower.AddReport(finds, Tower.ParseProgress(finds, find.Id + ":" + find.Amount), Tower.ParseCounts(find.Id + ":1"), 500));
        }

        [Fact]
        public void GatheringCountsOnlyTheSkillsAnObjectiveNames()
        {
            var part = PartWith(TowerObjectiveKind.Gather);
            var gather = part.Objectives.First(q => q.Kind == TowerObjectiveKind.Gather);
            var skill = gather.Skills[0];
            var other = new[] { "Woodcutting", "Mining", "Fishing", "Farming", "Gathering" }.First(s => !part.Objectives.Any(q => q.Skills.Contains(s)));
            Assert.True(Tower.Gathers(part, skill));
            Assert.False(Tower.Gathers(part, other));
            Assert.False(Tower.Gathers(part, "Attack"));
            Assert.False(Tower.Gathers(null, skill));

            var progress = Tower.ParseProgress(part, null);
            Assert.False(Tower.AddGathered(part, progress, other, 5));
            Assert.True(Tower.AddGathered(part, progress, skill, 5));
            Assert.Equal(5, progress[gather.Id]);
            Assert.True(Tower.AddGathered(part, progress, skill, gather.Amount * 2));
            Assert.Equal(gather.Amount, progress[gather.Id]);
            Assert.False(Tower.AddGathered(part, progress, skill, 1));
            // kill objectives never move by gathering
            foreach (var q in part.Objectives.Where(q => q.Kind == TowerObjectiveKind.Kill)) Assert.Equal(0, progress[q.Id]);
        }

        [Fact]
        public void ThePartsLevelsFollowTheCurveTowardTheCap()
        {
            // the owner, 2026-11-26: floor 1 at levels 1 to 100, floor 2 at 100 to 250, floor 3 at 250 to 400, then
            // flattening toward 999 around floor 10
            Assert.Equal(10, Tower.Level(1));
            Assert.Equal(100, Tower.Level(10));
            Assert.Equal(115, Tower.Level(11));
            Assert.Equal(130, Tower.Level(12));
            Assert.Equal(250, Tower.Level(20));
            Assert.Equal(265, Tower.Level(21));
            Assert.Equal(400, Tower.Level(30));
            // floor 4 (2026-12-01) is the first on the curve: fifteen a part where it starts, a little less at its end
            Assert.Equal(415, Tower.Level(31));
            Assert.InRange(Tower.Level(40), 535, 550);
            // floor 5 goes on from there: thirteen a part, twelve at its end
            Assert.InRange(Tower.Level(41), 550, 560);
            Assert.InRange(Tower.Level(50), 660, 675);
            // floor 6: eleven a part, ten at its end
            Assert.InRange(Tower.Level(51), 672, 685);
            Assert.InRange(Tower.Level(60), 765, 785);
            // floor 7: ten a part, eight at its end
            Assert.InRange(Tower.Level(61), 780, 790);
            Assert.InRange(Tower.Level(70), 855, 870);
            // floor 8: seven a part
            Assert.InRange(Tower.Level(71), 865, 875);
            Assert.InRange(Tower.Level(80), 925, 935);
            // floor 9: five a part
            Assert.InRange(Tower.Level(81), 932, 942);
            Assert.InRange(Tower.Level(90), 972, 985);
            Assert.InRange(Tower.Level(91), 975, 990);
            Assert.Equal(999, Tower.Level(100));
            Assert.Equal(999, Tower.Level(250));
            Assert.Equal(1, Tower.Level(0));
            for (var step = 1; step < 120; ++step)
            {
                var rise = Tower.Level(step + 1) - Tower.Level(step);
                Assert.InRange(rise, 0, 15);
                // past floor 3 the curve only flattens (a level of rounding either way)
                if (step > 30) Assert.True(rise <= Tower.Level(step) - Tower.Level(step - 1) + 1, "step " + step);
            }
            // every floor's parts are in its band
            foreach (var part in Tower.Floors)
            {
                var (lo, hi) = part.Floor == 1 ? (1, 100) : part.Floor == 2 ? (100, 250) : part.Floor == 3 ? (250, 400) : part.Floor == 4 ? (400, 550) : part.Floor == 5 ? (550, 675) : part.Floor == 6 ? (675, 785) : part.Floor == 7 ? (780, 870) : part.Floor == 8 ? (865, 935) : (930, 985);
                Assert.InRange(part.Level, lo, hi);
            }
        }

        [Fact]
        public void EveryFloorGivesFivePercentMoreExperienceWithNoCap()
        {
            Assert.Equal(0.05, Tower.ExpBonus(1), 9);
            Assert.Equal(0.15, Tower.ExpBonus(3), 9);
            Assert.Equal(0.50, Tower.ExpBonus(10), 9);
            Assert.Equal(1.00, Tower.ExpBonus(20), 9);
            Assert.Equal(0.0, Tower.ExpBonus(0), 9);
        }

        [Fact]
        public void SyncedGearIsTheBestWearableAtTheLevel()
        {
            // the Ancient (340) and Atlarus (400) sets count on floor 3: the table jumped from 280 to 500 before
            var at = new CombatSheet();
            at.Melee.Power = 100000; at.Melee.Accuracy = 100000; at.Armor = 100000;
            Tower.CapGear(at, 440);
            Assert.Equal(416, at.Melee.Power);
            Assert.Equal(Tower.MaxArmor(440), at.Armor);
            Assert.True(Tower.MaxArmor(340) > Tower.MaxArmor(339));
            Assert.True(Tower.MaxArmor(280) > Tower.MaxArmor(279));
        }

        [Fact]
        public void HiddenThingsTakeAboutThreeMinutesALittleLongerHigherUp()
        {
            // about three minutes of fighting each (the owner, 2026-11-26), so a part's finds are done well inside its
            // 20 to 30 minutes
            Assert.InRange(Tower.FindSeconds(Tower.FirstStep(1)), 150, 180);
            Assert.True(Tower.FindSeconds(Tower.FirstStep(2)) > Tower.FindSeconds(Tower.FirstStep(1)));
            Assert.True(Tower.FindSeconds(Tower.FirstStep(3)) > Tower.FindSeconds(Tower.FirstStep(2)));
            Assert.InRange(Tower.FindSeconds(Tower.FirstStep(3)), 180, 210);
            Assert.True(Tower.FindSeconds(1000) <= 240);
            foreach (var part in Tower.Floors)
                foreach (var q in part.Objectives.Where(q => q.Kind == TowerObjectiveKind.Find))
                    Assert.True(q.Amount * Tower.FindSeconds(part.Number) <= 20 * 60, part.Label);
            Assert.InRange(Tower.FindFarShare, 0.05, 1);
        }

        // ---- scaling by pressure ---------------------------------------------------------------------------------

        [Fact]
        public void PressureIsTheGroupAgainstTheSuggestedOneTimesItsStrength()
        {
            Assert.Equal(1.0, TowerPressure.Of(5, 1.0), 9);
            Assert.Equal(0.4, TowerPressure.Of(2, 1.0), 9);
            Assert.Equal(6.0, TowerPressure.Of(30, 1.0), 9);
            Assert.Equal(1.4, TowerPressure.Of(5, 1.4), 9);
            // strength counts between 1 and 1.5: weaker players do not shrink a fight, and nothing counts for more
            Assert.Equal(1.0, TowerPressure.Of(5, 0.3), 9);
            Assert.Equal(1.5, TowerPressure.Of(5, 9.0), 9);
            Assert.Equal(0.0, TowerPressure.Of(0, 1.0), 9);
            Assert.Equal(1.0, TowerPressure.Of(8, 1.0, 8), 9);
        }

        [Fact]
        public void AGroupsPressureComesFromEachPlayersStrength()
        {
            // fresh players: their number against the suggested group
            Assert.Equal(1.0, TowerPressure.Of(new[] { 1.0, 1.0, 1.0, 1.0, 1.0 }), 9);
            Assert.Equal(0.4, TowerPressure.Of(new[] { 1.0, 1.0 }), 9);
            // veterans count for more, up to one and a half
            Assert.Equal(1.4, TowerPressure.Of(new[] { 1.4, 1.4, 1.4, 1.4, 1.4 }), 9);
            Assert.Equal(1.5, TowerPressure.Of(new[] { 3.0, 3.0, 3.0, 3.0, 3.0 }), 9);
            // a newcomer far below the part is a twentieth of a head at least, and does not make the fight bigger
            var four = TowerPressure.Of(new[] { 1.0, 1.0, 1.0, 1.0 });
            var withNewcomer = TowerPressure.Of(new[] { 1.0, 1.0, 1.0, 1.0, 0.01 });
            Assert.Equal(0.8, four, 9);
            Assert.Equal(0.81, withNewcomer, 9);
            Assert.True(withNewcomer < TowerPressure.Of(new[] { 1.0, 1.0, 1.0, 1.0, 1.0 }));
            // a mixed group under a full one: the heads, and three quarters of what they have beyond fresh players
            // (0.9 of a full group: strength counts from 0.6 of a group on, all of it from a full group)
            Assert.Equal(0.75, TowerPressure.StrengthShare(0.9), 9);
            Assert.Equal(4.5 / 5 * (1 + 0.1 * 0.75), TowerPressure.Of(new[] { 1.5, 1.0, 1.0, 1.0, 0.5 }), 9);
            // a small group's strength is all its own: two veterans meet the fight two fresh players meet, and five
            // veterans the floor boss five fresh players meet (nearly: a sixteenth of their strength counts)
            Assert.Equal(0.4, TowerPressure.Of(new[] { 1.4, 1.4 }), 9);
            Assert.Equal(0.4, TowerPressure.Of(2, 1.5), 9);
            Assert.Equal(0.0, TowerPressure.StrengthShare(0.6), 9);
            Assert.Equal(1.0, TowerPressure.StrengthShare(1.0), 9);
            Assert.Equal(1.0, TowerPressure.StrengthShare(6.0), 9);
            Assert.InRange(TowerPressure.Of(5, 1.4, Tower.FloorBossGroup), 0.625, 0.65);
            Assert.Equal(1.4, TowerPressure.Of(5, 1.4), 9);
            // more heads or more strength never make a smaller fight
            for (var players = 1; players <= 40; players++)
                foreach (var strength in new[] { 1.0, 1.2, 1.5 })
                {
                    Assert.True(TowerPressure.Of(players + 1, strength) > TowerPressure.Of(players, strength));
                    Assert.True(TowerPressure.Of(players, strength) >= TowerPressure.Of(players, 1.0));
                }
            Assert.Equal(1.1, TowerPressure.GroupStrength(new[] { 1.5, 1.0, 1.0, 1.0, 0.5 }), 9);
            Assert.Equal(1.0, TowerPressure.GroupStrength(new double[0]), 9);
            Assert.Equal(0.0, TowerPressure.Of(new double[0]), 9);
            Assert.Equal(0.0, TowerPressure.Of((double[])null), 9);
            Assert.Equal(1.0, TowerPressure.Of(new[] { 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0 }, 8), 9);
        }

        [Fact]
        public void TheAmountsSetPartsOfTwentyToThirtyMinutes()
        {
            // the owner, 2026-11-26: a part takes five players about 20 to 30 minutes (25 on average), the first of a
            // floor the shortest and its last the longest. Five players make about 21 kills a minute (bots, 2026-11-27),
            // and players go for the kind the part needs most, so its kill objectives fill together
            // (from floor 4 the players wear the Elder sets: about 25 a minute in the simulator, not measured with bots yet)
            // (from the sixth part of floor 6 the sync level reaches the sets of levels 800 to 850, and the simulator's
            // five make 31 to 34 a minute on the parts whose monsters are at the part's level or under it: 30 here)
            double KillsAMinute(int floor) => floor >= 4 ? 25 : 21;
            // (floor 7's fifth to ninth parts sync to the sets of levels 875 to 925: the simulator's five make 33 to 38 a
            // minute there, 35 here; the knights and oracles of its last part bring that back to 25)
            double KillsAMinuteOn(TowerFloorDefinition p) =>
                p.Floor == 6 && Tower.PartOf(p.Number) >= 6 ? 30
                : p.Floor == 7 && Tower.PartOf(p.Number) >= 5 && Tower.PartOf(p.Number) <= 9 ? 35
                : KillsAMinute(p.Floor);
            int Kills(TowerFloorDefinition p) => p.Objectives.Where(q => q.Kind == TowerObjectiveKind.Kill).Sum(q => q.Amount);
            bool Gathers(TowerFloorDefinition p) => p.Objectives.Any(q => q.Kind == TowerObjectiveKind.Gather);
            foreach (var part in Tower.Floors)
            {
                var minutes = Kills(part) / KillsAMinuteOn(part) / (Gathers(part) ? 0.8 : 1);
                Assert.InRange(minutes, 14, 34);
            }
            for (var floor = 1; floor <= Tower.FloorCount; ++floor)
            {
                var parts = Tower.Floors.Where(p => p.Floor == floor && !Gathers(p)).ToList();
                Assert.True(Kills(parts.First()) < Kills(parts.Last()), "floor " + floor);
            }
            // a gather objective is more than the part's kills alone bring in while its kill objectives fill, so the
            // stream's gatherers shorten the part, and no more than twice that, so fighting alone still gets there
            foreach (var part in Tower.Floors)
            {
                foreach (var q in part.Objectives.Where(q => q.Kind == TowerObjectiveKind.Gather))
                {
                    var killsMeanwhile = Kills(part);
                    Assert.True(q.Amount > killsMeanwhile, part.Label);
                    Assert.True(q.Amount <= killsMeanwhile * 2, part.Label);
                }
            }
        }

        [Fact]
        public void AFullGroupOfFreshPlayersMeetsTheFixedNumbers()
        {
            foreach (var part in Tower.Floors)
            {
                var fixedBoss = Tower.Boss(part);
                var boss = Tower.Boss(part, 1.0);
                // its pool (a floor boss's is longer since knocked out players come back) and the blows of its floor
                Assert.Equal(part.IsFloorBoss ? TowerPressure.Scale(fixedBoss.Health, TowerPressure.FloorBossPool) : fixedBoss.Health, boss.Health);
                Assert.Equal(TowerPressure.Fury(part.Floor, part.IsFloorBoss) * part.Boss.Edge, boss.DamageScale, 9);
                // a guardian's own edge on its floor's fury stays near it
                Assert.InRange(part.Boss.Edge, 0.7, 1.5);
                Assert.Equal(Tower.Enemy(part, part.Enemies[0]).Health, Tower.Enemy(part, part.Enemies[0], 1.0).Health);
                Assert.Equal(part.Boss.AddsCount, TowerPressure.Helpers(part.Boss.AddsCount, part.Floor, 1.0));
            }
        }

        [Fact]
        public void AFloorBossIsMeasuredAgainstEightAndAMiniBossAgainstThePartsGroup()
        {
            foreach (var part in Tower.Floors)
                Assert.Equal(part.IsFloorBoss ? Tower.FloorBossGroup : Tower.SuggestedGroup, Tower.BossGroup(part));
            Assert.Equal(8, Tower.FloorBossGroup);
            // eight fresh players meet a floor boss's fixed numbers; five meet a smaller fight, softened helpers too
            var boss = Tower.Get(10);
            var eight = Tower.Boss(boss, TowerPressure.Of(8, 1.0, Tower.BossGroup(boss)));
            Assert.Equal(TowerPressure.Scale(Tower.Boss(boss).Health, TowerPressure.FloorBossPool), eight.Health);
            var five = TowerPressure.Of(5, 1.0, Tower.BossGroup(boss));
            Assert.Equal(0.625, five, 9);
            Assert.True(Tower.Boss(boss, five).Health < eight.Health);
            // five are a full group for the part: the softened blows of a group under eight, times all of the floor's fury
            Assert.True(TowerPressure.BossBlows(boss.Floor, five) < 1);
            Assert.Equal(TowerPressure.BossBlows(boss.Floor, five) * TowerPressure.Fury(boss.Floor, true), Tower.Boss(boss, five).DamageScale, 9);
            Assert.True(Tower.Boss(boss, five).DamageScale < eight.DamageScale);
            // two players meet two fifths of the fury, and of the longer pool
            var two = TowerPressure.Of(2, 1.0, Tower.BossGroup(boss));
            Assert.Equal(TowerPressure.BossBlows(boss.Floor, two) * (1 + (TowerPressure.Fury(boss.Floor, true) - 1) * 0.4), Tower.Boss(boss, two).DamageScale, 9);
            Assert.Equal(TowerPressure.BossBlows(boss.Floor, five), Tower.Enemy(boss, boss.Enemies[0], five, true).DamageScale, 9);
            // helpers of a full group or a crowd strike as always, and a part's own monsters by their floor's share,
            // whatever the group (Tower.MonsterBlows, 2026-11-30)
            Assert.Equal(1.0, Tower.Enemy(boss, boss.Enemies[0], 3.0, true).DamageScale, 9);
            Assert.Equal(Tower.MonsterBlows(boss.Floor), Tower.Enemy(boss, boss.Enemies[0], 0.4).DamageScale, 9);
            Assert.Equal(Tower.MonsterBlows(boss.Floor), Tower.Enemy(boss, boss.Enemies[0], 3.0).DamageScale, 9);
        }

        [Fact]
        public void NothingGoesBelowTheFixedNumbersForAFullGroupOrMore()
        {
            for (var floor = 1; floor <= 6; ++floor)
            {
                for (var pressure = 1.0; pressure <= 9; pressure += 0.25)
                {
                    Assert.True(TowerPressure.Health(floor, pressure) >= 1);
                    Assert.True(TowerPressure.BossBlows(floor, pressure) >= 1);
                    Assert.True(TowerPressure.BossBlows(floor, pressure) <= 1 + TowerPressure.MaxBlows + 1e-9);
                    Assert.True(TowerPressure.Helpers(3, floor, pressure) >= 3);
                    Assert.True(TowerPressure.RespawnSeconds(floor, pressure) <= Tower.EnemyRespawnSeconds);
                    Assert.True(TowerPressure.RespawnSeconds(floor, pressure) >= Tower.EnemyRespawnSeconds / TowerPressure.MaxRespawnSpeed - 1e-9);
                }
            }
        }

        [Fact]
        public void HowHardScalingBitesGrowsWithTheFloor()
        {
            // thirty fresh players: pressure 6
            Assert.Equal(3.0, TowerPressure.Health(1, 6), 9);  // 40%
            Assert.Equal(4.0, TowerPressure.Health(2, 6), 9);  // 60%
            Assert.Equal(5.0, TowerPressure.Health(3, 6), 9);  // 80%
            Assert.Equal(6.0, TowerPressure.Health(4, 6), 9);  // all of it
            Assert.Equal(6.0, TowerPressure.Health(9, 6), 9);
            for (var floor = 1; floor < 5; ++floor)
            {
                Assert.True(TowerPressure.Bite(floor) <= TowerPressure.Bite(floor + 1));
                Assert.True(TowerPressure.Health(floor, 3) <= TowerPressure.Health(floor + 1, 3));
            }
            Assert.True(TowerPressure.Health(4, 1000) <= TowerPressure.MaxHealthScale);
        }

        [Fact]
        public void SmallGroupsGetMercyThatShrinksWithTheFloor()
        {
            // two players (0.4): toward the group's size, down to the floor's mercy
            Assert.Equal(0.5, TowerPressure.Health(1, 0.4), 9);
            Assert.Equal(TowerPressure.Mercy(2), TowerPressure.Health(2, 0.4), 9);
            Assert.Equal(TowerPressure.Mercy(4), TowerPressure.Health(7, 0.4), 9);
            // four of five: the group's size, above every floor's mercy
            Assert.Equal(0.8, TowerPressure.Health(1, 0.8), 9);
            for (var floor = 1; floor < 5; ++floor)
            {
                Assert.True(TowerPressure.Mercy(floor) <= TowerPressure.Mercy(floor + 1));
                Assert.True(TowerPressure.Mercy(floor) >= 0.5 && TowerPressure.Mercy(floor) < 1);
                // a small group's fight is allowed to be harder higher up
                Assert.True(TowerPressure.SmallGroupHardness(floor, 0.4) <= TowerPressure.SmallGroupHardness(floor + 1, 0.4));
            }
            // a guardian's blows shrink for a small group (for two of five more than its health), never grow, and
            // come back steadily as the group fills
            for (var floor = 1; floor <= 5; ++floor)
            {
                var last = 0.0;
                for (var pressure = 0.1; pressure < 1; pressure += 0.1)
                {
                    var blows = TowerPressure.BossBlows(floor, pressure);
                    Assert.InRange(blows, 0.01, 1.0);
                    Assert.True(blows >= last);
                    last = blows;
                }
                Assert.True(TowerPressure.BossBlows(floor, 0.4) < TowerPressure.Health(floor, 0.4));
            }
            // two of five on floor 1: half the health, and blows that make the fight a quarter harder than a full group's
            Assert.Equal(1.24, TowerPressure.SmallGroupHardness(1, 0.4), 9);
            Assert.Equal(1.24 * 0.16 / 0.5, TowerPressure.BossBlows(1, 0.4), 9);
            // and it all meets at a full group
            Assert.Equal(1.0, TowerPressure.BossBlows(3, 1.0), 9);
            Assert.Equal(1.0, TowerPressure.Health(3, 1.0), 9);
            Assert.Equal(1.0, TowerPressure.BossBlows(3, 0.9999999), 5);
        }

        [Fact]
        public void AGuardianUnderACrowdHasMoreHealthMoreHelpersAndBlowsALittleHarder()
        {
            var part = Tower.Get(25);
            var boss = Tower.Boss(part);
            var crowd = Tower.Boss(part, TowerPressure.Of(30, 1.0));
            Assert.Equal(TowerPressure.Scale(boss.Health, 5.0), crowd.Health);
            Assert.InRange(crowd.DamageScale / (TowerPressure.Fury(part.Floor, false) * part.Boss.Edge), 1.01, 1 + TowerPressure.MaxBlows);
            // the fury of a floor: more than nothing everywhere, and a rule beyond the floors that exist
            for (var floor = 1; floor <= 12; floor++)
            {
                Assert.InRange(TowerPressure.Fury(floor, false), 1.2, 2.6);
                Assert.InRange(TowerPressure.Fury(floor, true), 1.2, 2.2);
                if (floor >= 3) Assert.True(TowerPressure.Fury(floor + 1, false) >= TowerPressure.Fury(floor, false));
            }
            Assert.Equal(0.4, TowerPressure.FuryShare(0.4), 9);
            Assert.Equal(1.0, TowerPressure.FuryShare(6), 9);
            Assert.True(TowerPressure.Helpers(part.Boss.AddsCount, part.Floor, 6) > part.Boss.AddsCount);
            // helpers: half of the scaling in their number, half in their health
            var helper = Tower.Enemy(part, part.Enemies[0], 6, true);
            var monster = Tower.Enemy(part, part.Enemies[0], 6);
            Assert.True(helper.Health < monster.Health);
            Assert.True(helper.Health > Tower.Enemy(part, part.Enemies[0]).Health);
            // its blows reach the sheet the fights use
            Assert.Equal(crowd.DamageScale, crowd.Sheet().DamageMultiplier, 9);
            Assert.Equal(1.0, boss.Sheet().DamageMultiplier, 9);
        }

        [Fact]
        public void AFreshSyncedPlayerHasStrengthOneAndWhatSyncDoesNotCapCountsForMore()
        {
            foreach (var step in new[] { 1, 7, 15, 30 })
            {
                var fresh = TowerPressure.Fresh(step);
                Assert.Equal(Tower.SyncLevel(step), fresh.CombatLevel);
                foreach (var style in new[] { AttackStyle.Melee, AttackStyle.Ranged, AttackStyle.Magic, AttackStyle.Healing })
                    Assert.Equal(1.0, TowerPressure.Strength(fresh, style, step), 6);

                // a level 999 character synced down with nothing sync does not cap is no stronger than a fresh one
                var veteran = TowerPressure.Fresh(step);
                Assert.True(TowerPressure.Strength(veteran, AttackStyle.Melee, step) <= 1.0001);

                // crits, damage and attack speed from trees and gems count
                var strong = TowerPressure.Fresh(step);
                strong.CritChance += 0.2;
                strong.DamageMultiplier = 1.2;
                strong.AttackSpeed = 1.1;
                var strength = TowerPressure.Strength(strong, AttackStyle.Melee, step);
                Assert.InRange(strength, 1.15, 1.6);
                // and every active skill in the loadout a little more
                Assert.Equal(strength + 3 * TowerPressure.StrengthPerActive, TowerPressure.Strength(strong, AttackStyle.Melee, step, 3), 9);

                // a player in worse gear is below one (the group's average is clamped, not the player)
                var weak = TowerPressure.Fresh(step);
                weak.Melee.Power /= 2;
                weak.Armor /= 2;
                Assert.True(TowerPressure.Strength(weak, AttackStyle.Melee, step) < 1);
            }
        }

        /// <summary>
        ///     Floor 4, the Dread Citadel (v0.9.8, 2026-12-01). The owner asked for more layouts a floor, so the climb
        ///     does not repeat itself: six for its ten parts, none used more than twice, and never the same one on two
        ///     parts in a row.
        /// </summary>
        [Fact]
        public void FloorFourIsTheDreadCitadel()
        {
            Assert.True(Tower.FloorCount >= 4);
            var band = Tower.FloorInfo(4);
            Assert.Equal("The Dread Citadel", band.Name);
            Assert.Equal(31, band.FirstFloor);
            Assert.Equal(40, band.LastFloor);
            Assert.Equal(Element.Fire, band.Element);
            Assert.True(band.Resistance.Fire > 0 && band.Resistance.Ice < 0);
            Assert.Equal("Hollow Sigil", band.Sigil);

            var town = Tower.TownFor(31);
            Assert.Equal("lingerwick", town.Key);
            Assert.Equal("Tower_Lingerwick", town.Layout);
            Assert.Same(town, Tower.Town("lingerwick"));
            Assert.Equal(new[] { "morrow", "wick", "dot", "barnaby", "dave" }, town.People.Select(p => p.Key));
            Assert.Equal(4, town.People.Count(p => p.Chain != null));
            Assert.Contains(town.People, p => p.Key == band.SigilAsker);
            // the town below is still Galewharf's
            Assert.Equal("galewharf", Tower.TownFor(30).Key);

            var areas = Tower.AreasOf(4);
            Assert.Equal(new[] { Tower.Bailey, Tower.Dungeons, Tower.GreatHall, Tower.Ramparts, Tower.Ossuary, Tower.ThroneRoom }, areas.Select(a => a.Layout));
            Assert.All(areas, a => Assert.InRange(a.Steps.Length, 1, 2));
            for (var step = 32; step <= 40; ++step) Assert.NotEqual(Tower.Get(step - 1).Layout, Tower.Get(step).Layout);
            Assert.Equal(new[] { 40 }, Tower.AreaOf(40).Steps);
            Assert.Equal("The Throne Room", Tower.AreaOf(40).Name);

            // its monsters are its own kinds (a kill of one never counts for a floor below), and every kind an
            // objective names is one of the part's
            var below = Tower.Floors.Where(p => p.Floor < 4).SelectMany(p => p.Enemies).Select(e => e.Id).ToHashSet();
            foreach (var part in Tower.Floors.Where(p => p.Floor == 4))
            {
                Assert.All(part.Enemies, e => Assert.DoesNotContain(e.Id, below));
                foreach (var q in part.Objectives.Where(q => q.Kind == TowerObjectiveKind.Kill))
                    Assert.Contains(part.Enemies, e => e.Id == q.Target);
                Assert.False(string.IsNullOrWhiteSpace(part.Boss.Line));
                Assert.InRange(part.Level, 415, 545);
            }
            Assert.True(Tower.Get(40).IsFloorBoss);
            Assert.Equal(Tower.FloorBossGroup, Tower.BossGroup(Tower.Get(40)));
            // the guardian's helpers are the part's first kind: the king's are his knights
            Assert.Equal("oathbound-knight", Tower.Get(40).Enemies[0].Id);

            // a gate of the floor: from one of its layouts, with a mini boss while the stream is below the throne room
            for (var seed = 0; seed < 40; ++seed)
            {
                var gate = Gates.Open(36, 480, new Random(seed), null, false);
                Assert.Equal(4, gate.Floor);
                Assert.Contains(gate.Layout, new[] { Tower.Bailey, Tower.Dungeons, Tower.GreatHall, Tower.Ramparts, Tower.Ossuary });
                Assert.False(Tower.IsFloorBoss(gate.BossStep));
            }
        }

        /// <summary>
        ///     Floor 5, the Emberforge Deeps (v0.9.8, 2026-12-01): a forge in a fire mountain. Six layouts for its ten
        ///     parts, three open places and three of rooms, none on two parts in a row; its fire is the first band's
        ///     element over 0.3.
        /// </summary>
        [Fact]
        public void FloorFiveIsTheEmberforgeDeeps()
        {
            Assert.True(Tower.FloorCount >= 5);
            var band = Tower.FloorInfo(5);
            Assert.Equal("The Emberforge Deeps", band.Name);
            Assert.Equal(41, band.FirstFloor);
            Assert.Equal(50, band.LastFloor);
            Assert.Equal(Element.Fire, band.Element);
            Assert.True(band.ElementShare > Tower.FloorInfo(4).ElementShare);
            Assert.True(band.Resistance.Fire > 0 && band.Resistance.Ice < 0);
            Assert.Equal("Ember Sigil", band.Sigil);

            var town = Tower.TownFor(41);
            Assert.Equal("bellowsend", town.Key);
            Assert.Equal("Tower_Bellowsend", town.Layout);
            Assert.Same(town, Tower.Town("bellowsend"));
            Assert.Equal(new[] { "borin", "dagny", "nugget", "magda", "cyberjoel" }, town.People.Select(p => p.Key));
            Assert.Equal(3, town.People.Count(p => p.Chain != null));
            Assert.Contains(town.People, p => p.Key == band.SigilAsker);
            Assert.Equal("lingerwick", Tower.TownFor(40).Key);

            var areas = Tower.AreasOf(5);
            Assert.Equal(new[] { Tower.AshRoad, Tower.Mines, Tower.Foundry, Tower.SlagPits, Tower.RuneVault, Tower.Crucible }, areas.Select(a => a.Layout));
            Assert.All(areas, a => Assert.InRange(a.Steps.Length, 1, 2));
            for (var step = 42; step <= 50; ++step) Assert.NotEqual(Tower.Get(step - 1).Layout, Tower.Get(step).Layout);
            Assert.Equal(new[] { 50 }, Tower.AreaOf(50).Steps);
            Assert.Equal("The Crucible", Tower.AreaOf(50).Name);
            // the places of rooms a gate walks
            Assert.True(Gates.HasRooms(Tower.Mines) && Gates.HasRooms(Tower.Foundry) && Gates.HasRooms(Tower.RuneVault));
            Assert.False(Gates.HasRooms(Tower.AshRoad) || Gates.HasRooms(Tower.SlagPits) || Gates.HasRooms(Tower.Crucible));

            AssertOwnKinds(5, 555, 670);
            Assert.True(Tower.Get(50).IsFloorBoss);
            Assert.Equal(Tower.FloorBossGroup, Tower.BossGroup(Tower.Get(50)));
            // the wyrm's helpers are its young
            Assert.Equal("ember-whelp", Tower.Get(50).Enemies[0].Id);

            for (var seed = 0; seed < 40; ++seed)
            {
                var gate = Gates.Open(46, 640, new Random(seed), null, false);
                Assert.Equal(5, gate.Floor);
                Assert.Contains(gate.Layout, new[] { Tower.AshRoad, Tower.Mines, Tower.Foundry, Tower.SlagPits, Tower.RuneVault });
                Assert.False(Tower.IsFloorBoss(gate.BossStep));
            }
        }

        /// <summary>
        ///     Floor 6, the Moonblossom Keep (v0.9.8, 2026-12-01): a castle under a moon that never sets. Six layouts
        ///     for its ten parts, four open places (one long and narrow) and two of rooms, none on two parts in a row;
        ///     poison again, and weak to fire, so floor 5's fire gear goes on working.
        /// </summary>
        [Fact]
        public void FloorSixIsTheMoonblossomKeep()
        {
            Assert.True(Tower.FloorCount >= 6);
            var band = Tower.FloorInfo(6);
            Assert.Equal("The Moonblossom Keep", band.Name);
            Assert.Equal(51, band.FirstFloor);
            Assert.Equal(60, band.LastFloor);
            Assert.Equal(Element.Poison, band.Element);
            Assert.True(band.Resistance.Poison > 0 && band.Resistance.Fire < 0);
            Assert.Equal("Moon Sigil", band.Sigil);

            var town = Tower.TownFor(51);
            Assert.Equal("mistwillow", town.Key);
            Assert.Equal("Tower_Mistwillow", town.Layout);
            Assert.Same(town, Tower.Town("mistwillow"));
            Assert.Equal(new[] { "daigo", "oolong", "mochi", "sumire", "judge" }, town.People.Select(p => p.Key));
            Assert.Equal(4, town.People.Count(p => p.Chain != null));
            Assert.Contains(town.People, p => p.Key == band.SigilAsker);
            Assert.Equal("bellowsend", Tower.TownFor(50).Key);

            var areas = Tower.AreasOf(6);
            Assert.Equal(new[] { Tower.CastleTown, Tower.Gardens, Tower.Dojo, Tower.CastleWalls, Tower.Pagoda, Tower.Tenshu }, areas.Select(a => a.Layout));
            Assert.All(areas, a => Assert.InRange(a.Steps.Length, 1, 2));
            for (var step = 52; step <= 60; ++step) Assert.NotEqual(Tower.Get(step - 1).Layout, Tower.Get(step).Layout);
            Assert.Equal(new[] { 60 }, Tower.AreaOf(60).Steps);
            Assert.Equal("The Keep's Hall", Tower.AreaOf(60).Name);
            Assert.True(Gates.HasRooms(Tower.Dojo) && Gates.HasRooms(Tower.Pagoda));
            Assert.False(Gates.HasRooms(Tower.CastleTown) || Gates.HasRooms(Tower.Gardens) || Gates.HasRooms(Tower.CastleWalls) || Gates.HasRooms(Tower.Tenshu));

            AssertOwnKinds(6, 675, 780);
            Assert.True(Tower.Get(60).IsFloorBoss);
            Assert.Equal(Tower.FloorBossGroup, Tower.BossGroup(Tower.Get(60)));
            // the shogun's helpers are his samurai
            Assert.Equal("moonblade-samurai", Tower.Get(60).Enemies[0].Id);

            for (var seed = 0; seed < 40; ++seed)
            {
                var gate = Gates.Open(56, 760, new Random(seed), null, false);
                Assert.Equal(6, gate.Floor);
                Assert.Contains(gate.Layout, new[] { Tower.CastleTown, Tower.Gardens, Tower.Dojo, Tower.CastleWalls, Tower.Pagoda });
                Assert.False(Tower.IsFloorBoss(gate.BossStep));
            }

            // every layout of the tower has its area name, and no two floors share a layout or a town
            var layouts = Tower.Floors.GroupBy(p => p.Layout).ToList();
            Assert.All(layouts, g => Assert.Single(g.Select(p => p.Floor).Distinct()));
            Assert.All(layouts, g => Assert.False(Tower.AreaName(g.Key).StartsWith("Tower_") || Tower.AreaName(g.Key) == g.Key.Substring(6), g.Key));
            var towns = Enumerable.Range(1, Tower.FloorCount).Select(f => Tower.TownFor(Tower.FirstStep(f)).Key).ToList();
            Assert.Equal(towns.Count, towns.Distinct().Count());
            // and no person's key is used in two towns (the game's talk lines are keyed by it)
            var people = towns.SelectMany(k => Tower.Town(k).People).Select(p => p.Key).ToList();
            Assert.Equal(people.Count, people.Distinct().Count());
        }

        /// <summary>
        ///     Floor 7, the Starfall Court (v0.9.8.5, 2026-12-15): an elven city in trees as tall as mountains. Six
        ///     layouts for its ten parts, four open places (one long and narrow) and two of rooms, none on two parts in a
        ///     row; ice again, and weak to lightning, so floor 3's storm gear pays again.
        /// </summary>
        [Fact]
        public void FloorSevenIsTheStarfallCourt()
        {
            Assert.True(Tower.FloorCount >= 7);
            var band = Tower.FloorInfo(7);
            Assert.Equal("The Starfall Court", band.Name);
            Assert.Equal(61, band.FirstFloor);
            Assert.Equal(70, band.LastFloor);
            Assert.Equal(Element.Ice, band.Element);
            Assert.Equal(Element.Lightning, band.WeakTo);
            Assert.Equal("Star Sigil", band.Sigil);

            var town = Tower.TownFor(61);
            Assert.Equal("glimmerroot", town.Key);
            Assert.Equal("Tower_Glimmerroot", town.Layout);
            Assert.Same(town, Tower.Town("glimmerroot"));
            Assert.Equal(new[] { "lirael", "tobias", "wren", "hollyhock" }, town.People.Select(p => p.Key));
            Assert.Equal(3, town.People.Count(p => p.Chain != null));
            Assert.Contains(town.People, p => p.Key == band.SigilAsker);
            Assert.Equal("mistwillow", Tower.TownFor(60).Key);

            var areas = Tower.AreasOf(7);
            Assert.Equal(new[] { Tower.SilverStair, Tower.Glade, Tower.StarLibrary, Tower.BoughBridges, Tower.Observatory, Tower.StarThrone }, areas.Select(a => a.Layout));
            Assert.All(areas, a => Assert.InRange(a.Steps.Length, 1, 2));
            for (var step = 62; step <= 70; ++step) Assert.NotEqual(Tower.Get(step - 1).Layout, Tower.Get(step).Layout);
            Assert.Equal(new[] { 70 }, Tower.AreaOf(70).Steps);
            Assert.Equal("The Starfall Throne", Tower.AreaOf(70).Name);
            Assert.True(Gates.HasRooms(Tower.StarLibrary) && Gates.HasRooms(Tower.Observatory));
            Assert.False(Gates.HasRooms(Tower.SilverStair) || Gates.HasRooms(Tower.Glade) || Gates.HasRooms(Tower.BoughBridges) || Gates.HasRooms(Tower.StarThrone));

            AssertOwnKinds(7, 780, 870);
            Assert.True(Tower.Get(70).IsFloorBoss);
            Assert.Equal(Tower.FloorBossGroup, Tower.BossGroup(Tower.Get(70)));
            // the queen's helpers are her knights
            Assert.Equal("silverleaf-knight", Tower.Get(70).Enemies[0].Id);

            for (var seed = 0; seed < 40; ++seed)
            {
                var gate = Gates.Open(66, 850, new Random(seed), null, false);
                Assert.Equal(7, gate.Floor);
                Assert.Contains(gate.Layout, new[] { Tower.SilverStair, Tower.Glade, Tower.StarLibrary, Tower.BoughBridges, Tower.Observatory });
                Assert.False(Tower.IsFloorBoss(gate.BossStep));
            }
        }

        /// <summary>
        ///     Floor 8, the Sunken Fleet (2026-12-26): the floor of a sea that hangs overhead. Six layouts for its ten parts,
        ///     two of them rooms, none on two parts in a row; lightning again, and weak to poison, so floor 6's gear pays
        ///     again.
        /// </summary>
        [Fact]
        public void FloorEightIsTheSunkenFleet()
        {
            Assert.True(Tower.FloorCount >= 8);
            var band = Tower.FloorInfo(8);
            Assert.Equal("The Sunken Fleet", band.Name);
            Assert.Equal(71, band.FirstFloor);
            Assert.Equal(80, band.LastFloor);
            Assert.Equal(Element.Lightning, band.Element);
            Assert.Equal(Element.Poison, band.WeakTo);
            Assert.Equal("Tide Sigil", band.Sigil);

            var town = Tower.TownFor(71);
            Assert.Equal("saltlantern", town.Key);
            Assert.Equal("Tower_Saltlantern", town.Layout);
            Assert.Equal(new[] { "maren", "haddock", "pearl", "bess" }, town.People.Select(p => p.Key));
            Assert.Equal(3, town.People.Count(p => p.Chain != null));
            Assert.Contains(town.People, p => p.Key == band.SigilAsker);
            Assert.Equal("glimmerroot", Tower.TownFor(70).Key);

            var areas = Tower.AreasOf(8);
            Assert.Equal(new[] { Tower.ShipGraveyard, Tower.KelpForest, Tower.SmugglersCave, Tower.SunkenPort, Tower.Flagship, Tower.Maelstrom }, areas.Select(a => a.Layout));
            Assert.All(areas, a => Assert.InRange(a.Steps.Length, 1, 2));
            for (var step = 72; step <= 80; ++step) Assert.NotEqual(Tower.Get(step - 1).Layout, Tower.Get(step).Layout);
            Assert.Equal(new[] { 80 }, Tower.AreaOf(80).Steps);
            Assert.Equal("The Maelstrom", Tower.AreaOf(80).Name);
            Assert.True(Gates.HasRooms(Tower.SmugglersCave) && Gates.HasRooms(Tower.Flagship));
            Assert.False(Gates.HasRooms(Tower.ShipGraveyard) || Gates.HasRooms(Tower.KelpForest) || Gates.HasRooms(Tower.SunkenPort) || Gates.HasRooms(Tower.Maelstrom));

            AssertOwnKinds(8, 865, 935);
            Assert.True(Tower.Get(80).IsFloorBoss);
            Assert.Equal(Tower.FloorBossGroup, Tower.BossGroup(Tower.Get(80)));
            // the captain's helpers are his crew
            Assert.Equal("drowned-sailor", Tower.Get(80).Enemies[0].Id);

            for (var seed = 0; seed < 40; ++seed)
            {
                var gate = Gates.Open(76, 920, new Random(seed), null, false);
                Assert.Equal(8, gate.Floor);
                Assert.DoesNotContain(gate.Layout, new[] { Tower.Maelstrom });
                Assert.False(Tower.IsFloorBoss(gate.BossStep));
            }
        }

        /// <summary>
        ///     Floor 9, the Everlasting Noon (2026-12-28): an empire on the clouds whose emperor stopped the sun. Six layouts
        ///     for its ten parts, two of them rooms, none on two parts in a row; fire again, and weak to ice, so floor 7's
        ///     gear pays again.
        /// </summary>
        [Fact]
        public void FloorNineIsTheEverlastingNoon()
        {
            Assert.True(Tower.FloorCount >= 9);
            var band = Tower.FloorInfo(9);
            Assert.Equal("The Everlasting Noon", band.Name);
            Assert.Equal(81, band.FirstFloor);
            Assert.Equal(90, band.LastFloor);
            Assert.Equal(Element.Fire, band.Element);
            Assert.Equal(Element.Ice, band.WeakTo);
            Assert.Equal("Sun Sigil", band.Sigil);

            var town = Tower.TownFor(81);
            Assert.Equal("longnoon", town.Key);
            Assert.Equal("Tower_Longnoon", town.Layout);
            Assert.Equal(new[] { "titus", "nona", "lucilla", "vesper" }, town.People.Select(p => p.Key));
            Assert.Equal(3, town.People.Count(p => p.Chain != null));
            Assert.Contains(town.People, p => p.Key == band.SigilAsker);
            Assert.Equal("saltlantern", Tower.TownFor(80).Key);

            var areas = Tower.AreasOf(9);
            Assert.Equal(new[] { Tower.SunSteps, Tower.Vineyards, Tower.Baths, Tower.Forum, Tower.Senate, Tower.Colosseum }, areas.Select(a => a.Layout));
            Assert.All(areas, a => Assert.InRange(a.Steps.Length, 1, 2));
            for (var step = 82; step <= 90; ++step) Assert.NotEqual(Tower.Get(step - 1).Layout, Tower.Get(step).Layout);
            Assert.Equal(new[] { 90 }, Tower.AreaOf(90).Steps);
            Assert.Equal("The Colosseum", Tower.AreaOf(90).Name);
            Assert.True(Gates.HasRooms(Tower.Baths) && Gates.HasRooms(Tower.Senate));
            Assert.False(Gates.HasRooms(Tower.SunSteps) || Gates.HasRooms(Tower.Vineyards) || Gates.HasRooms(Tower.Forum) || Gates.HasRooms(Tower.Colosseum));

            AssertOwnKinds(9, 930, 985);
            Assert.True(Tower.Get(90).IsFloorBoss);
            Assert.Equal(Tower.FloorBossGroup, Tower.BossGroup(Tower.Get(90)));
            // the emperor's helpers are his guard, and he is the only one who can pull the sun
            Assert.Equal("sun-legionary", Tower.Get(90).Enemies[0].Id);
            Assert.Equal(new[] { 90 }, Tower.Floors.Where(p => p.Boss.Shades > 0).Select(p => p.Number));

            for (var seed = 0; seed < 40; ++seed)
            {
                var gate = Gates.Open(86, 965, new Random(seed), null, false);
                Assert.Equal(9, gate.Floor);
                Assert.DoesNotContain(gate.Layout, new[] { Tower.Colosseum });
                Assert.False(Tower.IsFloorBoss(gate.BossStep));
            }
        }

        // a floor's monsters are its own kinds (a kill of one never counts for a floor below), every kind an objective
        // names is one of the part's, every guardian has its line, and every model has a name
        private static void AssertOwnKinds(int floor, int lowest, int highest)
        {
            var below = Tower.Floors.Where(p => p.Floor < floor).SelectMany(p => p.Enemies).Select(e => e.Id).ToHashSet();
            foreach (var part in Tower.Floors.Where(p => p.Floor == floor))
            {
                Assert.Equal(2, part.Enemies.Length);
                Assert.All(part.Enemies, e => Assert.DoesNotContain(e.Id, below));
                Assert.All(part.Enemies, e => Assert.False(string.IsNullOrWhiteSpace(e.Model)));
                foreach (var q in part.Objectives.Where(q => q.Kind == TowerObjectiveKind.Kill))
                    Assert.Contains(part.Enemies, e => e.Id == q.Target);
                Assert.False(string.IsNullOrWhiteSpace(part.Boss.Line));
                Assert.False(string.IsNullOrWhiteSpace(part.Boss.Model));
                Assert.InRange(part.Level, lowest, highest);
                // whoever asks for something on a part is one of the floor's town people
                var town = Tower.TownFor(part.Number);
                foreach (var q in part.Objectives.Where(q => !string.IsNullOrEmpty(q.Npc)))
                    Assert.Contains(town.People, p => p.Key == q.Npc);
            }
            // one kind, one name and one look, wherever it stands on the floor
            foreach (var kind in Tower.Floors.Where(p => p.Floor == floor).SelectMany(p => p.Enemies).GroupBy(e => e.Id))
            {
                Assert.Single(kind.Select(e => e.Name).Distinct());
                Assert.Single(kind.Select(e => e.Model).Distinct());
            }
        }

        /// <summary>
        ///     Level sync knows the Dreadforged pieces (level 450): floor 4's first three parts sync to 457 to 489, and
        ///     their players counted as wearing level 400 gear against monsters of 415 to 445.
        /// </summary>
        [Fact]
        public void LevelSyncKnowsTheDreadforgedPieces()
        {
            CombatSheet Capped(int level)
            {
                var s = new CombatSheet();
                s.Melee.Power = 100000; s.Melee.Accuracy = 100000; s.Magic.Power = 100000; s.Ranged.Power = 100000; s.Armor = 100000;
                Tower.CapGear(s, level);
                return s;
            }
            Assert.Equal(416, Capped(449).Melee.Power);
            Assert.Equal(429 + 73, Capped(450).Melee.Power);   // the Dreadforged Battleaxe and the rest of the kit
            Assert.Equal(343 + 68, Capped(450).Melee.Accuracy);
            Assert.Equal(390 + 78, Capped(450).Magic.Power);   // the Dreadforged Staff
            Assert.Equal(Capped(400).Ranged.Power, Capped(450).Ranged.Power); // no Dreadforged bow
            Assert.Equal(1080 + 226 - 181, Capped(450).Armor); // the Dreadforged Shield for the Atlarus one
            Assert.Equal(587, Capped(500).Melee.Power);
            Assert.InRange(Tower.SyncLevel(31), 450, 499);
            Assert.InRange(Tower.SyncLevel(33), 450, 499);
            Assert.True(Tower.SyncLevel(34) >= 500);
        }

        // ---- a floor's areas (section 13) --------------------------------------------------------------------------

        [Fact]
        public void EveryPartIsInOneAreaOfItsFloor()
        {
            for (var floor = 1; floor <= Tower.FloorCount; ++floor)
            {
                var areas = Tower.AreasOf(floor);
                Assert.NotEmpty(areas);
                // every part once, each area named, one area per layout
                var steps = areas.SelectMany(a => a.Steps).ToList();
                Assert.Equal(Tower.PartsIn(floor), steps.Count);
                Assert.Equal(steps.Count, steps.Distinct().Count());
                Assert.Equal(areas.Count, areas.Select(a => a.Layout).Distinct().Count());
                foreach (var area in areas)
                {
                    Assert.Equal(floor, area.Floor);
                    Assert.False(string.IsNullOrWhiteSpace(area.Name));
                    Assert.DoesNotContain("Tower_", area.Name);
                    Assert.Equal(area.Steps.OrderBy(s => s), area.Steps);
                    foreach (var step in area.Steps)
                    {
                        Assert.Equal(area.Layout, Tower.Get(step).Layout);
                        Assert.Same(area, Tower.AreaOf(step));
                    }
                }
                // in the order the climb reaches them: the floor's first part is in the first area
                Assert.Equal(Tower.FirstStep(floor), areas[0].FirstStep);
                for (var i = 1; i < areas.Count; ++i) Assert.True(areas[i].FirstStep > areas[i - 1].FirstStep);
            }
            Assert.Empty(Tower.AreasOf(Tower.FloorCount + 1));
            Assert.Null(Tower.AreaOf(Tower.TopFloor + 1));
        }

        [Fact]
        public void TheFirstFloorsAreasAreTheCourtyardTheMarshAndTheCrypt()
        {
            var areas = Tower.AreasOf(1);
            Assert.Equal(new[] { "The Courtyard", "The Drowned Marsh", "The Crypt" }, areas.Select(a => a.Name));
            Assert.Equal(new[] { 1, 2, 5, 6 }, areas[0].Steps);
            Assert.Equal(new[] { 3, 8 }, areas[1].Steps);
            Assert.Equal(new[] { 4, 7, 9, 10 }, areas[2].Steps);
        }

        // ---- what a kill is worth by the group (section 13) ----------------------------------------------------------

        [Fact]
        public void AKillByTheSuggestedGroupCountsAsOne()
        {
            for (var floor = 1; floor <= 6; ++floor)
            {
                Assert.Equal(1, TowerPace.KillWeight(floor, Tower.SuggestedGroup), 6);
                Assert.Equal(1, TowerPace.KillRate(floor, Tower.SuggestedGroup), 6);
            }
            Assert.Equal(1, TowerPace.TimeShare(Tower.SuggestedGroup), 6);
            Assert.Equal(1, TowerPace.GatherWeight(TowerPace.SuggestedGatherers), 6);
        }

        [Fact]
        public void FewPlayersKillsCountForMoreAndACrowdsForWhatItsTougherMonstersTake()
        {
            for (var floor = 1; floor <= 6; ++floor)
            {
                // with packs on every spot a kill is mostly fighting (TowerPace.FightShare): two players kill faster
                // a head than five, so their kills count a little more; a crowd meets monsters with more health the
                // higher the floor, so its kills come slower and count for less on floor 1 and more from floor 3 up
                Assert.InRange(TowerPace.KillWeight(floor, 2), 1.0, 1.4);
                Assert.InRange(TowerPace.KillWeight(floor, 10), 0.75, 1.15);
                Assert.InRange(TowerPace.KillWeight(floor, 30), 0.65, 1.5);
                Assert.True(TowerPace.KillWeight(floor, 2) > 1);
                // a lone player is one head at least, however weak: nothing to gain below it
                Assert.Equal(TowerPace.KillWeight(floor, 1), TowerPace.KillWeight(floor, 0.25), 6);
            }
            // the time aimed for: two players 1.4 times five's, ten about 0.8 times, thirty about 0.6 times
            Assert.Equal(1.4, TowerPace.TimeShare(2), 2);
            Assert.InRange(TowerPace.TimeShare(10), 0.78, 0.86);
            Assert.InRange(TowerPace.TimeShare(30), 0.56, 0.66);
            Assert.True(TowerPace.GatherWeight(1) > 1.4);
            Assert.True(TowerPace.GatherWeight(12) < 0.35);
        }

        [Fact]
        public void MoreHeadsAlwaysMakeMoreProgressSoNobodyGainsByLeaving()
        {
            // what a part gets a minute is the kills a group makes times what each is worth: it must only grow with the
            // group, on every floor, or leaving a part (or keeping players off it) would speed its objectives up
            for (var floor = 1; floor <= 8; ++floor)
            {
                var before = 0.0;
                for (var heads = 1.0; heads <= 200; heads += 0.25)
                {
                    var progress = TowerPace.KillRate(floor, heads) * TowerPace.KillWeight(floor, heads);
                    Assert.True(progress > before, $"floor {floor}, {heads} heads: {progress} after {before}");
                    before = progress;
                }
            }
            var gathered = 0.0;
            for (var gatherers = 1; gatherers <= 100; ++gatherers)
            {
                var progress = gatherers * TowerPace.GatherWeight(gatherers);
                Assert.True(progress > gathered);
                gathered = progress;
            }
        }

        [Fact]
        public void HeadsCountAWeakPlayerAsAShareAndNobodyAsMoreThanOne()
        {
            Assert.Equal(3, TowerPace.Heads(new[] { 1.0, 1.4, 1.2 }), 6);
            Assert.Equal(1 + 0.5 + TowerPressure.MinHead, TowerPace.Heads(new[] { 1.0, 0.5, 0.05 }), 6);
            Assert.Equal(0, TowerPace.Heads(new double[0]));
        }

        [Fact]
        public void WeightedKillsCarryWhatIsNotAWholeKillYet()
        {
            var part = Tower.Get(1);
            var kill = part.Objectives.First(q => q.Kind == TowerObjectiveKind.Kill);
            var progress = Tower.ParseProgress(part, null);
            var fractions = new Dictionary<string, double>();

            // three kills worth 1.4 each: four whole ones, 0.2 carried
            Assert.True(Tower.AddReport(part, progress, new Dictionary<string, int> { [kill.Id] = 3 }, 500, fractions, 1.4));
            Assert.Equal(4, progress[kill.Id]);
            Assert.Equal(0.2, fractions[kill.Id], 6);
            // two more worth 0.45 each: 1.1 with what was carried
            Assert.True(Tower.AddReport(part, progress, new Dictionary<string, int> { [kill.Id] = 2 }, 500, fractions, 0.45));
            Assert.Equal(5, progress[kill.Id]);
            Assert.Equal(0.1, fractions[kill.Id], 6);

            // saved and read back: whole numbers for everyone, the rest kept beside them
            var text = Tower.FormatProgress(progress, fractions);
            Assert.Contains(kill.Id + ":5.10", text);
            Assert.Equal(5, Tower.ParseProgress(part, text)[kill.Id]);
            Assert.Equal(0.1, Tower.ParseFractions(text)[kill.Id], 6);
            Assert.Equal(5, Tower.ParseCounts(text)[kill.Id]);
            // progress saved before there were fractions reads as it did
            Assert.Equal(12, Tower.ParseProgress(part, kill.Id + ":12")[kill.Id]);
            Assert.Empty(Tower.ParseFractions(kill.Id + ":12"));

            // nothing goes past the amount, and a finished objective carries nothing
            Assert.True(Tower.AddReport(part, progress, new Dictionary<string, int> { [kill.Id] = 500 }, 500, fractions, 1.4));
            Assert.Equal(kill.Amount, progress[kill.Id]);
            Assert.False(fractions.ContainsKey(kill.Id));
            Assert.False(Tower.AddReport(part, progress, new Dictionary<string, int> { [kill.Id] = 5 }, 500, fractions, 1.4));
        }

        [Fact]
        public void FindsAreWholeWhateverAKillIsWorthAndGatheringCarriesItsShare()
        {
            var find = Tower.Floors.First(f => f.Objectives.Any(q => q.Kind == TowerObjectiveKind.Find));
            var thing = find.Objectives.First(q => q.Kind == TowerObjectiveKind.Find);
            var progress = Tower.ParseProgress(find, null);
            var fractions = new Dictionary<string, double>();
            Assert.True(Tower.AddReport(find, progress, new Dictionary<string, int> { [thing.Id] = 1 }, 500, fractions, 0.5));
            Assert.Equal(1, progress[thing.Id]);
            Assert.False(fractions.ContainsKey(thing.Id));

            var gather = Tower.Floors.First(f => f.Objectives.Any(q => q.Kind == TowerObjectiveKind.Gather));
            var material = gather.Objectives.First(q => q.Kind == TowerObjectiveKind.Gather);
            progress = Tower.ParseProgress(gather, null);
            fractions.Clear();
            // five rounds by a lone gatherer, each worth 1.55
            Assert.True(Tower.AddGathered(gather, progress, material.Skills[0], 5 * TowerPace.GatherWeight(1), fractions));
            Assert.Equal(7, progress[material.Id]);
            Assert.InRange(fractions[material.Id], 0.7, 0.8);
            // and every kill on the part counts for it too, at what a kill is worth
            Assert.True(Tower.AddReport(gather, progress, new Dictionary<string, int> { [Tower.AllKills] = 10 }, 500, fractions, 0.5));
            Assert.Equal(12, progress[material.Id]);
        }

        [Fact]
        public void TheMeanHitShareIsWhatTheDiceGive()
        {
            var random = new SeededRandom(5);
            var sum = 0.0;
            const int rolls = 200000;
            for (var i = 0; i < rolls; ++i) sum += CombatMath.RollHitShare(random);
            Assert.Equal(TowerPressure.MeanHitShare, sum / rolls, 2);
        }

        [Theory]
        [InlineData("Ashigaru Spearman", "Ashigaru Spearmen")]
        [InlineData("Moonblade Samurai", "Moonblade Samurai")]
        [InlineData("Night Kunoichi", "Night Kunoichi")]
        [InlineData("Crow Tengu", "Crow Tengu")]
        [InlineData("Weeping Yurei", "Weeping Yurei")]
        [InlineData("Pampered Wagyu", "Pampered Wagyu")]
        [InlineData("Runebound Armor", "Runebound Armor")]
        [InlineData("Frozen Ronin", "Frozen Ronin")]
        [InlineData("Storm Ninja", "Storm Ninjas")]
        [InlineData("Dust Bunny", "Dust Bunnies")]
        [InlineData("Citadel Guard", "Citadel Guards")]
        [InlineData("Oni Brute", "Oni Brutes")]
        public void MonstersAreNamedRightWhenThereAreMany(string one, string many)
        {
            Assert.Equal(many, Tower.Plural(one));
        }

        [Fact]
        public void ACrowdCountsAsWhatItDeals()
        {
            // one player's head: their strength, a whole head at most and a twentieth at least
            Assert.Equal(0.05, TowerPressure.MinHead, 9);
            Assert.Equal(1.0, TowerPressure.Head(1.0), 9);
            Assert.Equal(1.0, TowerPressure.Head(1.6), 9);
            Assert.Equal(0.4, TowerPressure.Head(0.4), 9);
            Assert.Equal(TowerPressure.MinHead, TowerPressure.Head(0.01), 9);
            Assert.Equal(TowerPressure.MinHead, TowerPressure.Head(0), 9);

            // A stream's crowd: five players at the part's level and twenty far below it, who deal a twentieth of a
            // fresh player's damage each. The twenty are one more head, not five more (a quarter each made a guardian
            // twice the five's own fight, with one head's worth of help).
            var crowd = new List<double> { 1.0, 1.0, 1.0, 1.0, 1.0 };
            for (var i = 0; i < 20; ++i) crowd.Add(0.05);
            Assert.Equal(6.0 / 5, TowerPressure.Of(crowd), 9);
            Assert.Equal(6.0, TowerPace.Heads(crowd), 9);
            // and far weaker ones still count: nobody is brought along for nothing
            for (var i = 0; i < 20; ++i) crowd[5 + i] = 0.001;
            Assert.Equal(6.0 / 5, TowerPressure.Of(crowd), 9);

            // what the tower was tuned with is as it was: fresh players are whole heads, whatever their number
            for (var players = 1; players <= 40; ++players)
            {
                var fresh = Enumerable.Repeat(1.0, players).ToArray();
                Assert.Equal(TowerPressure.Of(players, 1.0), TowerPressure.Of(fresh), 9);
                Assert.Equal(TowerPressure.Of(players, 1.0, Tower.FloorBossGroup), TowerPressure.Of(fresh, Tower.FloorBossGroup), 9);
            }

            // a player between the two counts as what they are, as before
            Assert.Equal((4 + 0.5) / 5, TowerPressure.Of(new[] { 1.0, 1.0, 1.0, 1.0, 0.5 }), 9);

            // every player added makes the fight a little bigger, never smaller
            var growing = new List<double> { 1.0, 1.0, 1.0 };
            var last = TowerPressure.Of(growing);
            foreach (var s in new[] { 0.0, 0.03, 0.2, 0.6, 1.0, 1.3 })
            {
                growing.Add(s);
                var now = TowerPressure.Of(growing);
                Assert.True(now > last, $"a player of strength {s}");
                last = now;
            }
        }

        [Fact]
        public void AGuardiansSlamTakesAShareOfAPlayersHealthAtMost()
        {
            Assert.Equal(0.4, TowerPressure.AreaBlowHealth, 9);
            var slam = new TowerBoss().SlamShare;
            var spit = new TowerBoss().SpitShare;
            // a slam on a player with 1000 health: 240 at most, a spit (twice the blow) 480
            Assert.Equal(1000 * 0.4 * slam, TowerPressure.AreaBlow(900, 1000, slam), 9);
            Assert.Equal(1000 * 0.4 * spit, TowerPressure.AreaBlow(900, 1000, spit), 9);
            Assert.True(TowerPressure.AreaBlow(900, 1000, slam) < TowerPressure.AreaBlow(900, 1000, spit));
            // a blow under the cap is as it was
            Assert.Equal(40, TowerPressure.AreaBlow(40, 1000, slam), 9);
            Assert.Equal(1000 * 0.4 * slam, TowerPressure.AreaBlow(1000 * 0.4 * slam, 1000, slam), 9);
            // a blow always costs something, and a player without a health number or a blow without a share is not judged
            Assert.Equal(1, TowerPressure.AreaBlow(50, 2, slam), 9);
            Assert.Equal(0, TowerPressure.AreaBlow(0, 1000, slam), 9);
            Assert.Equal(50, TowerPressure.AreaBlow(50, 0, slam), 9);
            Assert.Equal(50, TowerPressure.AreaBlow(50, 10, 0), 9);
            // two slams never fell a player at full health, whoever they are
            Assert.True(2 * TowerPressure.AreaBlowHealth * slam < 1);
        }

        [Theory]
        [InlineData(1, Element.Poison, Element.Fire)]
        [InlineData(2, Element.Ice, Element.Fire)]
        [InlineData(3, Element.Lightning, Element.Poison)]
        [InlineData(4, Element.Fire, Element.Ice)]
        [InlineData(5, Element.Fire, Element.Ice)]
        [InlineData(6, Element.Poison, Element.Fire)]
        [InlineData(7, Element.Ice, Element.Lightning)]
        [InlineData(8, Element.Lightning, Element.Poison)]
        [InlineData(9, Element.Fire, Element.Ice)]
        public void AFloorSaysWhatItDealsAndWhatItIsWeakTo(int floor, Element deals, Element weakTo)
        {
            var band = Tower.BandOf((floor - 1) * 10 + 1);
            Assert.Equal(floor, band.Number);
            Assert.Equal(deals, band.Element);
            Assert.Equal(weakTo, band.WeakTo);
        }

        private sealed class SeededRandom : ICombatRandom
        {
            private readonly Random random;
            public SeededRandom(int seed) { random = new Random(seed); }
            public double Next() => random.NextDouble();
        }
    }
}
