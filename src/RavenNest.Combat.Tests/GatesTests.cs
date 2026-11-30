using System;
using System.Linq;
using RavenNest.Combat;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>Gates (the game's docs/tower-worlds-proposal.md section 16): ranks, the climb's cap, the pull and the theme.</summary>
    public class GatesTests
    {
        [Theory]
        [InlineData(1, GateRank.E)]
        [InlineData(49, GateRank.E)]
        [InlineData(50, GateRank.D)]
        [InlineData(199, GateRank.C)]
        [InlineData(200, GateRank.B)]
        [InlineData(599, GateRank.A)]
        [InlineData(600, GateRank.S)]
        [InlineData(999, GateRank.S)]
        public void RanksFollowLevels(int level, GateRank rank) => Assert.Equal(rank, Gates.RankOf(level));

        [Fact]
        public void RanksCoverEveryLevelOnce()
        {
            foreach (GateRank r in Enum.GetValues(typeof(GateRank)))
            {
                Assert.Equal(r, Gates.RankOf(Gates.MinLevel(r)));
                Assert.Equal(r, Gates.RankOf(Gates.TopLevel(r)));
            }
        }

        [Fact]
        public void TheClimbCapsTheRank()
        {
            // floor 1 (levels 10 to 100): E then D; floor 2 (115 to 250): C then B; floor 3 (265 to 400): B then A
            Assert.Equal(GateRank.E, Gates.Cap(1));
            Assert.Equal(GateRank.D, Gates.Cap(5));
            Assert.Equal(GateRank.C, Gates.Cap(Tower.StepOf(2, 1)));
            Assert.Equal(GateRank.B, Gates.Cap(Tower.LastStep(2)));
            Assert.Equal(GateRank.A, Gates.Cap(Tower.LastStep(3)));
            // a strong group never goes over the cap, a weak one gets its own rank
            Assert.Equal(GateRank.D, Gates.Pick(GateRank.D, 900));
            Assert.Equal(GateRank.E, Gates.Pick(GateRank.A, 30));
            Assert.True(Gates.Allowed(GateRank.D, 5));
            Assert.False(Gates.Allowed(GateRank.C, 5));
        }

        [Fact]
        public void AStrongGroupInALowGateMeetsAPullNotItsOwnLevel()
        {
            // level 900 players on a stream at floor 1, part 5 (level 50): a D gate
            var level = Gates.MonsterLevel(GateRank.D, 900, Gates.ClimbLevel(5));
            Assert.Equal(75, level); // 50 and at most half of it again
            Assert.Equal(94, Gates.SyncLevelFor(level));
            // a group at the rank's level meets the rank
            Assert.Equal(60, Gates.MonsterLevel(GateRank.D, 60, 100));
            // in an S gate a level 900 group at the top of the climb meets itself
            Assert.Equal(900, Gates.MonsterLevel(GateRank.S, 900, 999));
            // inside the rank: its own level; a little above it: a little pull (199 and a quarter of the 101 above)
            Assert.Equal(160, Gates.MonsterLevel(GateRank.C, 160, 250));
            Assert.Equal(224, Gates.MonsterLevel(GateRank.C, 300, 250));
        }

        [Fact]
        public void RedGatesAreStrongerAndPayATierMore()
        {
            Assert.True(Gates.MonsterLevel(GateRank.C, 150, 250, red: true) > Gates.MonsterLevel(GateRank.C, 150, 250));
            Assert.Equal(0, Gates.LootTier(GateRank.E, false));
            Assert.Equal(0, Gates.LootTier(GateRank.D, false));
            Assert.Equal(1, Gates.LootTier(GateRank.C, false));
            Assert.Equal(4, Gates.LootTier(GateRank.S, false));
            Assert.Equal(4, Gates.LootTier(GateRank.S, true));
            Assert.Equal(1, Gates.LootTier(GateRank.D, true));
        }

        [Fact]
        public void AGateComesFromAReachedFloorOnly()
        {
            var random = new Random(7);
            for (var streamStep = 1; streamStep <= Tower.TopFloor + 1; ++streamStep)
            {
                for (var i = 0; i < 20; ++i)
                {
                    var group = random.Next(1, 1000);
                    var gate = Gates.Open(streamStep, group, random);
                    var climb = Gates.ClimbStep(streamStep);
                    Assert.True(gate.Floor <= Tower.FloorOf(climb));
                    Assert.True(gate.Rank <= Gates.Cap(streamStep));
                    Assert.All(gate.Steps, s => Assert.True(s <= climb && Tower.Get(s).Layout == gate.Layout));
                    Assert.Contains(gate.BossStep, gate.Steps);
                    Assert.True(gate.Level >= 1 && gate.Level <= Gates.MaxLevel);
                    Assert.NotNull(gate.Part);
                    Assert.NotEmpty(gate.Part.Enemies);
                    Assert.NotNull(gate.Part.Boss);
                    Assert.Equal(gate.Level, gate.Part.Level);
                    // nothing in a gate counts for the climb
                    Assert.All(gate.Part.Objectives, o => Assert.Equal(TowerObjectiveKind.Guardian, o.Kind));
                    Assert.Contains(gate.Goal, Gates.Built);
                }
            }
        }

        [Fact]
        public void TheGuardianIsABeatenMiniBossWhenThereIsOne()
        {
            var random = new Random(3);
            // a stream on floor 1, part 10: the crypt's beaten minis are parts 4, 7 and 9
            for (var i = 0; i < 30; ++i)
            {
                var gate = Gates.Open(10, 90, random, GateGoal.Boss, red: false);
                Assert.Equal(Tower.Crypt, gate.Layout);
                Assert.Contains(gate.BossStep, new[] { 4, 7, 9 });
                Assert.False(gate.Red);
            }
        }

        [Fact]
        public void EveryGoalButWavesWalksRoomsWhenTheFloorHasThem()
        {
            // a stream on floor 2, part 4 has the glacier (open) and the ice vault (rooms)
            foreach (var goal in new[] { GateGoal.Boss, GateGoal.Race, GateGoal.Vault, GateGoal.Escort })
                Assert.Equal(Tower.FrostVault, Gates.Open(Tower.StepOf(2, 4), 160, new Random(5), goal, false).Layout);
            Assert.Equal(Tower.Glacier, Gates.Open(Tower.StepOf(2, 4), 160, new Random(5), GateGoal.Waves, false).Layout);
            // floor 3 has no rooms: every goal runs in an open place
            Assert.False(Gates.HasRooms(Gates.Open(Tower.LastStep(3), 380, new Random(5), GateGoal.Escort, false).Layout));
        }

        [Fact]
        public void EveryFifthPartAsksForItsFloorsSigils()
        {
            for (var floor = 1; floor <= Tower.FloorCount; ++floor)
            {
                var band = Tower.FloorInfo(floor);
                for (var step = band.FirstFloor; step <= band.LastFloor; ++step)
                {
                    var q = Tower.GateItemOf(Tower.Get(step));
                    if (Tower.PartOf(step) % 5 != 0) { Assert.Null(q); continue; }
                    Assert.NotNull(q);
                    Assert.Equal(band.Sigil, q.Target);
                    Assert.Equal(Tower.IsFloorBoss(step) ? 3 : 2, q.Amount);
                    Assert.True(q.Counted);
                    Assert.Contains(Tower.TownFor(step).People, n => n.Key == q.Npc);
                    // before the guardian, so the guardian stays the last objective
                    Assert.Equal(TowerObjectiveKind.Guardian, Tower.Get(step).Objectives.Last().Kind);
                }
            }
        }

        [Fact]
        public void AClearedGateBringsSigilsUpToWhatThePartAsks()
        {
            Assert.Equal(1, Tower.GateSigils(1, false));
            Assert.Equal(2, Tower.GateSigils(3, false));
            Assert.Equal(4, Tower.GateSigils(10, true));
            var part = Tower.Get(5);
            var progress = new System.Collections.Generic.Dictionary<string, int>();
            Assert.Equal(1, Tower.AddGateItems(part, progress, 1));
            Assert.False(Tower.ObjectivesDone(part, progress));
            Assert.Equal(1, Tower.AddGateItems(part, progress, 3));
            Assert.Equal(0, Tower.AddGateItems(part, progress, 3));
            Assert.Equal(2, progress[Tower.GateItemOf(part).Id]);
            // a part that asks for none counts nothing
            Assert.Equal(0, Tower.AddGateItems(Tower.Get(4), progress, 3));
        }

        [Fact]
        public void FittingKeepsTheRank()
        {
            var gate = Gates.Open(Tower.LastStep(2), 230, new Random(1), GateGoal.Waves, red: false);
            var rank = gate.Rank;
            Gates.Fit(gate, 900);
            Assert.Equal(rank, gate.Rank);
            Assert.True(gate.Level > Gates.BaseLevel(rank, 230, gate.ClimbLevel));
            Assert.Equal(Gates.SyncLevelFor(gate.Level), gate.SyncLevel);
        }
    }
}
