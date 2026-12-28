using System;
using System.Collections.Generic;

namespace RavenNest.Combat
{
    /// <summary>A gate's rank, E (the lowest) to S, by the level of its monsters (<see cref="Gates.RankOf"/>).</summary>
    public enum GateRank
    {
        E = 0,
        D = 1,
        C = 2,
        B = 3,
        A = 4,
        S = 5,
    }

    /// <summary>
    ///     What a gate asks of the players who go in (the game's docs/tower-worlds-proposal.md sections 4 and 16). A
    ///     list of kinds so more can come; <see cref="Gates.Built"/> says which ones the game runs.
    /// </summary>
    public enum GateGoal
    {
        /// <summary>Through the rooms (or the place's monsters), then its guardian: the classic dungeon.</summary>
        Boss = 0,
        /// <summary>Hold out against waves of the floor's monsters for a time, then its guardian.</summary>
        Waves = 1,
        /// <summary>The boss goal against the clock: beating it adds a reward roll.</summary>
        Race = 2,
        /// <summary>Few fights and more chests along the rooms, a small guardian.</summary>
        Vault = 3,
        /// <summary>A lost person of the floor's town walks out through the rooms; the monsters go for them.</summary>
        Escort = 4,
    }

    /// <summary>
    ///     One gate (a dungeon, from v0.9.8): a rift from a tower floor the stream has reached, in that floor's look
    ///     with its monsters and one of its guardians (docs/tower-worlds-proposal.md section 16). Opened with
    ///     <see cref="Gates.Open"/>, fitted to the group that went in with <see cref="Gates.Fit"/>.
    /// </summary>
    public sealed class GateDefinition
    {
        public GateRank Rank;
        public GateGoal Goal;
        /// <summary>A red gate: nobody leaves until its guardian falls; stronger, one tier better loot.</summary>
        public bool Red;
        /// <summary>The floor it comes from (its look, element and monsters).</summary>
        public int Floor;
        /// <summary>The layout scene it is in ("Tower_Crypt").</summary>
        public string Layout = "";
        /// <summary>The parts of <see cref="Layout"/> on the floor the stream has reached: whose monsters it has.</summary>
        public int[] Steps = Array.Empty<int>();
        /// <summary>The part whose guardian guards it.</summary>
        public int BossStep;
        /// <summary>The level of the stream's climb: no gate goes above it.</summary>
        public int ClimbLevel;

        /// <summary>The level its monsters fight at, set by <see cref="Gates.Fit"/> (until then the rank's).</summary>
        public int Level;
        /// <summary>The level players count at inside it (<see cref="Tower.Sync"/>), set by <see cref="Gates.Fit"/>.</summary>
        public int SyncLevel;
        /// <summary>
        ///     The gate as a part, for the tower's code that fills a place and makes its monsters and guardian: the
        ///     floor's monsters of <see cref="Steps"/> at <see cref="Level"/>, the guardian of <see cref="BossStep"/>.
        /// </summary>
        public TowerFloorDefinition Part;

        public string RankName => Gates.Name(Rank);
        /// <summary>"A C-rank gate", "A red B-rank gate".</summary>
        public string Title => (Red ? "A red " : "A ") + RankName + "-rank gate";
        /// <summary>The loot tier the server rolls its rewards from (the dungeon drop table's tiers).</summary>
        public int LootTier => Gates.LootTier(Rank, Red);
    }

    /// <summary>
    ///     The rules of gates, shared by the game (which opens and runs them) and the server (which checks what a gate
    ///     may be and pays for it). The owner's decisions of 2026-11-26 and 2026-11-30:
    ///     <list type="bullet">
    ///         <item>ranks by level, the same for every stream (<see cref="MinLevel"/>);</item>
    ///         <item>the stream's climb caps the rank, the joined players pick it within the cap;</item>
    ///         <item>a strong group in a low gate finds it fairly easy, not trivial: the monsters are pulled a little
    ///         toward the group and the players are synced down, looser than on a tower part (<see cref="Fit"/>);</item>
    ///         <item>a gate's floor is one the stream has reached, never one above it.</item>
    ///     </list>
    /// </summary>
    public static class Gates
    {
        /// <summary>The lowest level of each rank, E to S.</summary>
        private static readonly int[] RankFloor = { 1, 50, 100, 200, 350, 600 };

        /// <summary>The highest level a gate can be (the tower's own cap).</summary>
        public const int MaxLevel = 999;

        /// <summary>
        ///     How far toward a stronger group a gate's monsters are pulled: a quarter of the way from the rank's level
        ///     to the group's, and never more than <see cref="MaxPullShare"/> of the rank's level on top of it.
        /// </summary>
        public const double Pull = 0.25;
        public const double MaxPullShare = 0.5;

        /// <summary>
        ///     Players count at the gate's level times this inside it (the tower's <see cref="Tower.SyncMargin"/> is
        ///     1.1): strong players still feel strong, but a level 900 group is not a level 900 group in a D gate.
        /// </summary>
        public const double SyncMargin = 1.25;

        /// <summary>A red gate's monsters stand this much above a plain gate's level.</summary>
        public const double RedLevel = 1.1;

        /// <summary>About one gate in this many is red.</summary>
        public const int RedOneIn = 12;

        /// <summary>The goals the game runs.</summary>
        public static readonly GateGoal[] Built = { GateGoal.Boss, GateGoal.Waves, GateGoal.Race, GateGoal.Vault, GateGoal.Escort };

        /// <summary>The waves goal wants an open place; every other goal walks rooms when the floor has them.</summary>
        public static bool WantsRooms(GateGoal goal) => goal != GateGoal.Waves;

        /// <summary>The most extra chest rolls a gate's goal can earn (a red gate's one comes on top).</summary>
        public const int MaxExtraRolls = 2;

        /// <summary>
        ///     A race's clock in seconds, by whether the place has rooms: through the place and its guardian in this
        ///     long earns the race's extra roll. A guess until gates have been played (2026-11-30).
        /// </summary>
        public static int RaceSeconds(bool rooms) => rooms ? 6 * 60 : 5 * 60;

        /// <summary>A vault holds this share of a place's monsters (few fights, more chests).</summary>
        public const double VaultMonsters = 0.35;

        /// <summary>A vault's guardian is this much of a guardian (a small one).</summary>
        public const double VaultGuardian = 0.6;

        /// <summary>The layouts that have rooms (a <c>TowerRoute</c> in the game): a gate walks them.</summary>
        public static readonly string[] RoomLayouts = { Tower.Crypt, Tower.FrostVault, Tower.GreatHall, Tower.Dungeons, Tower.Ossuary, Tower.Ramparts, Tower.Bailey, Tower.Mines, Tower.Foundry, Tower.RuneVault, Tower.Dojo, Tower.Pagoda, Tower.StarLibrary, Tower.Observatory, Tower.SmugglersCave, Tower.Flagship, Tower.Baths, Tower.Senate };

        public static bool HasRooms(string layout) => Array.IndexOf(RoomLayouts, layout) >= 0;

        public static string Name(GateRank rank) => rank.ToString();

        /// <summary>The lowest level of a rank.</summary>
        public static int MinLevel(GateRank rank) => RankFloor[(int)rank];

        /// <summary>The highest level of a rank: the next rank's lowest less one, <see cref="MaxLevel"/> for S.</summary>
        public static int TopLevel(GateRank rank) => rank >= GateRank.S ? MaxLevel : RankFloor[(int)rank + 1] - 1;

        /// <summary>The rank of a level: E under 50, D 50 to 99, C 100 to 199, B 200 to 349, A 350 to 599, S from 600.</summary>
        public static GateRank RankOf(int level)
        {
            var rank = GateRank.E;
            for (var i = 0; i < RankFloor.Length; ++i) if (level >= RankFloor[i]) rank = (GateRank)i;
            return rank;
        }

        /// <summary>
        ///     The step a stream climbs on, within the tower: the step it stores, or the top part once every floor is
        ///     cleared (its step is one past the top then).
        /// </summary>
        public static int ClimbStep(int streamStep) => Math.Max(1, Math.Min(Tower.TopFloor, streamStep));

        /// <summary>The level of the part a stream is on: no gate of the stream goes above it.</summary>
        public static int ClimbLevel(int streamStep) => Tower.Level(ClimbStep(streamStep));

        /// <summary>The highest rank a stream's gates can have: the rank of the level of the part it is on.</summary>
        public static GateRank Cap(int streamStep) => RankOf(ClimbLevel(streamStep));

        /// <summary>The rank for a group of a level under a cap: the group's own rank, never above the cap.</summary>
        public static GateRank Pick(GateRank cap, int groupLevel)
        {
            var own = RankOf(groupLevel);
            return own < cap ? own : cap;
        }

        /// <summary>
        ///     The level a rank's gate is at for a group, before any pull: the group's level held inside the rank and
        ///     under the climb's level.
        /// </summary>
        public static int BaseLevel(GateRank rank, int groupLevel, int climbLevel)
        {
            var low = MinLevel(rank);
            var high = Math.Max(low, Math.Min(TopLevel(rank), climbLevel));
            return Math.Max(low, Math.Min(high, groupLevel));
        }

        /// <summary>
        ///     The level a gate's monsters fight at for a group: its base level, pulled a quarter of the way toward a
        ///     stronger group (at most half the base again), and a red gate's a tenth above that. A group at the rank's
        ///     level meets the rank.
        /// </summary>
        public static int MonsterLevel(GateRank rank, int groupLevel, int climbLevel, bool red = false)
        {
            var level = (double)BaseLevel(rank, groupLevel, climbLevel);
            if (groupLevel > level) level += Math.Min(Pull * (groupLevel - level), MaxPullShare * level);
            if (red) level *= RedLevel;
            return Math.Max(1, Math.Min(MaxLevel, (int)Math.Round(level)));
        }

        /// <summary>The level players count at in a gate whose monsters are at <paramref name="monsterLevel"/>.</summary>
        public static int SyncLevelFor(int monsterLevel) => Math.Min(MaxLevel, (int)Math.Ceiling(monsterLevel * SyncMargin));

        /// <summary>The loot tier for a rank: E and D the common table (0), C 1, B 2, A 3, S 4 (the heroic table); red one up, at most 4.</summary>
        public static int LootTier(GateRank rank, bool red)
        {
            var tier = rank <= GateRank.D ? 0 : (int)rank - 1;
            if (red) tier++;
            return Math.Min(4, tier);
        }

        /// <summary>
        ///     The part a gate of a level takes its floor from: the highest reached step whose level is at or under it
        ///     (the first part when none is).
        /// </summary>
        public static int ThemeStep(int level, int streamStep)
        {
            var climb = ClimbStep(streamStep);
            var best = 1;
            for (var step = 1; step <= climb; ++step) if (Tower.Level(step) <= level) best = step;
            return best;
        }

        /// <summary>
        ///     Opens a gate for a stream on <paramref name="streamStep"/> whose players are about <paramref name="groupLevel"/>
        ///     (the game takes the players who would likely go in): its rank, floor, layout, goal, guardian, and whether
        ///     it is red. Its level is the rank's for that group until <see cref="Fit"/> fits it to the group that went in.
        /// </summary>
        public static GateDefinition Open(int streamStep, int groupLevel, Random random, GateGoal? goal = null, bool? red = null)
        {
            random = random ?? new Random();
            var climbLevel = ClimbLevel(streamStep);
            var rank = Pick(Cap(streamStep), groupLevel);
            var baseLevel = BaseLevel(rank, groupLevel, climbLevel);
            var floor = Tower.FloorOf(ThemeStep(baseLevel, streamStep));
            var climb = ClimbStep(streamStep);

            // the floor's layouts the stream has reached, each with its reached parts
            var layouts = new List<TowerArea>();
            foreach (var area in Tower.AreasOf(floor))
                if (area.FirstStep > 0 && area.FirstStep <= climb) layouts.Add(area);
            if (layouts.Count == 0) layouts.AddRange(Tower.AreasOf(Tower.FloorOf(1)));

            var wantGoal = goal ?? Built[random.Next(Built.Length)];
            // the boss goal likes rooms, waves an open place; any layout runs either
            var fitting = layouts.FindAll(a => WantsRooms(wantGoal) == HasRooms(a.Layout));
            var pickFrom = fitting.Count > 0 ? fitting : layouts;
            var chosen = pickFrom[random.Next(pickFrom.Count)];

            var steps = new List<int>();
            foreach (var s in chosen.Steps) if (s <= climb) steps.Add(s);
            if (steps.Count == 0) steps.Add(chosen.FirstStep);

            var gate = new GateDefinition
            {
                Rank = rank,
                Goal = wantGoal,
                Red = red ?? random.Next(RedOneIn) == 0,
                Floor = floor,
                Layout = chosen.Layout,
                Steps = steps.ToArray(),
                BossStep = BossStepOf(steps, climb, random),
                ClimbLevel = climbLevel,
            };
            Fit(gate, groupLevel);
            return gate;
        }

        /// <summary>
        ///     The part whose guardian guards a gate: a beaten mini boss of the layout (the floor's guardians come back
        ///     in its gates), else the layout's next one; never a floor boss while a mini boss is there.
        /// </summary>
        private static int BossStepOf(List<int> steps, int climb, Random random)
        {
            var beaten = steps.FindAll(s => s < climb && !Tower.IsFloorBoss(s));
            if (beaten.Count > 0) return beaten[random.Next(beaten.Count)];
            var minis = steps.FindAll(s => !Tower.IsFloorBoss(s));
            if (minis.Count > 0) return minis[0];
            return steps[0];
        }

        /// <summary>
        ///     Fits a gate to the group that went in: its monsters' level (<see cref="MonsterLevel"/>), the level players
        ///     count at, and the gate as a part (<see cref="GateDefinition.Part"/>). The rank does not change: it was
        ///     announced when the gate opened.
        /// </summary>
        public static void Fit(GateDefinition gate, int groupLevel)
        {
            gate.Level = MonsterLevel(gate.Rank, groupLevel, gate.ClimbLevel, gate.Red);
            gate.SyncLevel = SyncLevelFor(gate.Level);
            gate.Part = PartOf(gate);
        }

        /// <summary>
        ///     The gate as a part: the guardian's part as the base (its step gives the floor's element and look), the
        ///     monsters of all its reached parts of the layout, at the gate's level. Nothing in it counts for the climb:
        ///     it has no objectives but the guardian.
        /// </summary>
        public static TowerFloorDefinition PartOf(GateDefinition gate)
        {
            var source = Tower.Get(gate.BossStep) ?? Tower.Get(1);
            var enemies = new List<TowerEnemy>();
            var seen = new HashSet<string>();
            foreach (var step in gate.Steps)
            {
                var part = Tower.Get(step);
                if (part == null) continue;
                foreach (var e in part.Enemies) if (seen.Add(e.Id)) enemies.Add(e);
            }
            if (enemies.Count == 0) enemies.AddRange(source.Enemies);

            return new TowerFloorDefinition
            {
                Number = source.Number,
                Name = gate.Title,
                Description = source.Description,
                Level = gate.Level,
                GroupSize = Tower.SuggestedGroup,
                Layout = gate.Layout,
                Enemies = enemies.ToArray(),
                Boss = source.Boss,
                Objectives = new[]
                {
                    new TowerObjective { Id = Tower.GuardianId, Kind = TowerObjectiveKind.Guardian, Target = source.Boss?.Id ?? "", Amount = 1, Text = "Defeat " + (source.Boss?.Name ?? "the guardian") },
                },
            };
        }

        /// <summary>
        ///     Whether a gate a game reports is one the stream could have had: its rank within the stream's cap. The
        ///     server pays a gate only when this holds.
        /// </summary>
        public static bool Allowed(GateRank rank, int streamStep) => rank >= GateRank.E && rank <= Cap(streamStep);
    }
}
