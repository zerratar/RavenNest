using RavenNest.Combat;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.CombatSimulator
{
    /// <summary>
    ///     The classes against each other (2026-12-01, after Luan's note that mages out-damage everyone in the tower;
    ///     until now every table compared a class with itself or a group with the tower).
    ///
    ///     classes [runs]   a fighter of each style at several levels in the standard kit, alone: damage per second
    ///                      against one enemy, a pack of four and a boss (PathScenarios' fight: the same enemies, the
    ///                      same 1.5 s swing, the loadout used on cooldown). Without skill points, and with every node
    ///                      of the style's tree that its level opens (with the best ending at 999). First with the same
    ///                      walk to the next enemy for everyone, then with reach: a bow and a staff strike from 15 m, a
    ///                      blade from 2.4 m.
    ///     crowd [runs]     what reach alone does in a crowd: a group of thirds (melee, ranged, magic) with no skill
    ///                      points, enemies appearing some metres off one after another, each one living only a few
    ///                      seconds under everyone's blows. Each style's share of the damage against an equal share.
    ///     points           what the levels earn and what the trees cost: when a branch and its ending can be had.
    /// </summary>
    public static class ClassScenarios
    {
        private static readonly int[] Levels = { 50, 150, 300, 500, 750, 999 };

        private sealed class Class
        {
            public string Name;
            public AttackStyle Style;
            public SkillTree Tree;
            /// <summary>A second tree whose open nodes are learned too (a melee fighter with Attack and Strength both trained).</summary>
            public SkillTree? Also;
            public string Loadout;
            /// <summary>A dual wielder: a one-handed weapon in each hand (Twin Blades, a node of the Precision tree).</summary>
            public bool Twin;
        }

        private static readonly Class[] Classes =
        {
            new Class { Name = "Melee (Might)", Style = AttackStyle.Melee, Tree = SkillTree.Might, Loadout = "crushing-blow,leap,cleave,whirlwind" },
            new Class { Name = "Melee (Precision)", Style = AttackStyle.Melee, Tree = SkillTree.Precision, Loadout = "sweeping-strike,thousand-cuts,flurry,expose-weakness" },
            new Class { Name = "Melee (Precision, twin)", Style = AttackStyle.Melee, Tree = SkillTree.Precision, Loadout = "sweeping-strike,thousand-cuts,flurry,expose-weakness", Twin = true },
            new Class { Name = "Melee (both trees)", Style = AttackStyle.Melee, Tree = SkillTree.Might, Also = SkillTree.Precision, Loadout = "cleave,whirlwind,flurry,crushing-blow" },
            new Class { Name = "Melee (both, twin)", Style = AttackStyle.Melee, Tree = SkillTree.Might, Also = SkillTree.Precision, Loadout = "cleave,whirlwind,flurry,crushing-blow", Twin = true },
            new Class { Name = "Ranged (Marksman)", Style = AttackStyle.Ranged, Tree = SkillTree.Marksman, Loadout = "rapid-fire,piercing-shot,arrow-rain,multishot" },
            new Class { Name = "Magic (Elements)", Style = AttackStyle.Magic, Tree = SkillTree.Elements, Loadout = "meteor,chain-lightning,fireball,toxic-cloud" },
        };

        private static readonly (string name, Action<PathScenarios.Setup> shape)[] Fights =
        {
            ("one", s => { s.Health = 0.9; s.Offence = 0.25; }),
            ("pack of 4", s => { s.Pack = 4; s.Health = 0.9; s.Offence = 0.25; }),
            ("boss", s => { s.Boss = true; s.Health = 0.9; s.Offence = 1; }),
        };

        /// <summary>
        ///     A boss's pool: what this class's build without an ending deals in 90 s, then the next boss. (Until the
        ///     second pass on the endings the boss here was endless: it never fell under 80% of its health, so Clean
        ///     Kill's bonus on the healthy counted for the whole fight and nobody's bonus on the low ever did.)
        /// </summary>
        private static double BossPool(GearPicker gear, Class c, string nodes, string loadout, double arrival, int runs)
        {
            var probe = new PathScenarios.Setup { Name = "probe", Style = c.Style, TwinBlades = c.Twin, Build = nodes.Length == 0 ? new SkillBuild() : PathScenarios.Build(nodes, loadout, null), Boss = true, BossPool = 1e12, Health = 0.9, Offence = 1, Arrival = arrival, FirstArrival = arrival };
            return PathScenarios.Fight(gear, probe, Math.Max(8, runs / 4), 7).Damage / probe.Seconds * 90;
        }

        // the walk to the next enemy: a blade has to get there (the tables' 2 s), a bow or staff is in reach almost at once
        private const double MeleeWalk = 2.0;
        private const double RangedWalk = 0.5;

        // every node of the tree that the level opens, below the endings; the loadout's actives among them
        private static (string nodes, string loadout) Open(Class c, int level)
        {
            var open = SkillTrees.Of(c.Tree).Concat(c.Also.HasValue ? SkillTrees.Of(c.Also.Value) : Enumerable.Empty<SkillNode>()).Where(n => !n.Capstone && n.RequiredLevel <= level).ToList();
            var nodes = string.Join(";", open.Select(n => n.Id + ":" + n.MaxRank));
            var loadout = string.Join(",", c.Loadout.Split(',').Where(id => open.Any(n => n.Id == id)));
            return (nodes, loadout);
        }

        private static int CostOf(string nodes) =>
            nodes.Length == 0 ? 0 : nodes.Split(';').Sum(x => { var n = SkillTrees.Get(x.Split(':')[0]); return n.Cost * int.Parse(x.Split(':')[1]); });

        /// <param name="options">
        ///     "brief": only the tables with the tree and with reach; "pack=8": the pack's size; and other numbers to try
        ///     for a skill: "fireball.MaxTargets=3", "cleave.Amount=1.0", "toxic-cloud.Cooldown=30", "leap.Tier=1".
        /// </param>
        public static void Run(GearPicker allGear, int runs, string[] options)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var brief = options.Contains("brief");
            var pack = 4;
            foreach (var o in options)
            {
                var eq = o.IndexOf('=');
                if (eq < 0) continue;
                var key = o.Substring(0, eq);
                var value = double.Parse(o.Substring(eq + 1), System.Globalization.CultureInfo.InvariantCulture);
                if (key == "pack") { pack = (int)value; continue; }
                var dot = key.IndexOf('.');
                var node = dot > 0 ? SkillTrees.Get(key.Substring(0, dot)) : null;
                if (node == null) { Console.WriteLine("Unknown: " + o); continue; }
                switch (key.Substring(dot + 1).ToLowerInvariant())
                {
                    case "maxtargets": node.Active.MaxTargets = (int)value; break;
                    case "cooldown": node.Active.Cooldown = value; break;
                    case "amount": node.Active.Effects[0].Amount = value; break;
                    case "tier": node.Tier = (int)value; break;
                    default: Console.WriteLine("Unknown: " + o); continue;
                }
                Console.WriteLine("Trying " + o);
            }
            Fights[1] = ("pack of " + pack, s => { s.Pack = pack; s.Health = 0.9; s.Offence = 0.25; });
            var gear = allGear.Standard();
            Console.WriteLine($"Classes alone, damage per second over 300 s, {runs} runs. Standard kit of the level, the enemies of PathScenarios (their level, 75% of the kit's armor).");
            Console.WriteLine("'vs melee' is against Melee (Might) in the same column. Builds: every node of the tree the level opens (* costs more points than all eight combat skills at that level earn).");

            foreach (var reach in brief ? new[] { true } : new[] { false, true })
            {
                foreach (var withBuild in brief ? new[] { true } : new[] { false, true })
                {
                    Console.WriteLine();
                    Console.WriteLine((withBuild ? "WITH the tree" : "NO skill points") + (reach ? ", WITH REACH (next enemy: a blade 2.0 s, a bow or staff 0.5 s)" : ", same walk for all (2.0 s)"));
                    foreach (var (fightName, shape) in Fights)
                    {
                        Console.WriteLine($"  {fightName}");
                        Console.WriteLine($"    {"",-20}" + string.Join("", Levels.Select(l => $"{"Lv " + l,16}")));
                        double[] baseline = null;
                        foreach (var c in Classes)
                        {
                            if (!withBuild && (c.Tree == SkillTree.Precision || c.Also.HasValue || c.Twin)) continue; // the same fighter as Might without points
                            var cells = new double[Levels.Length];
                            var marks = new string[Levels.Length];
                            for (var i = 0; i < Levels.Length; i++)
                            {
                                var level = Levels[i];
                                PathScenarios.Level = level;
                                var (nodes, loadout) = withBuild ? Open(c, level) : ("", "");
                                marks[i] = withBuild && CostOf(nodes) > SkillTrees.EarnedPoints(level * 8) ? "*" : " ";
                                var endings = withBuild && level >= SkillTrees.TierLevels[4] && !c.Also.HasValue && !c.Twin ? SkillTrees.Capstones(c.Tree).Select(n => n.Id).ToArray() : new string[] { null };
                                var best = 0.0;
                                var walk = reach && c.Style != AttackStyle.Melee ? RangedWalk : MeleeWalk;
                                var pool = fightName == "boss" ? BossPool(gear, c, nodes, loadout, walk, runs) : 0;
                                foreach (var ending in endings)
                                {
                                    var setup = new PathScenarios.Setup
                                    {
                                        Name = c.Name, Style = c.Style, TwinBlades = c.Twin,
                                        Build = nodes.Length == 0 ? new SkillBuild() : PathScenarios.Build(nodes, loadout, ending),
                                    };
                                    shape(setup);
                                    setup.BossPool = pool;
                                    setup.Arrival = walk;
                                    setup.FirstArrival = reach ? setup.Arrival : 0;
                                    best = Math.Max(best, PathScenarios.Fight(gear, setup, runs, 11).Damage / setup.Seconds);
                                }
                                cells[i] = best;
                            }
                            if (baseline == null) baseline = cells;
                            Console.WriteLine($"    {c.Name,-20}" + string.Join("", cells.Select((d, i) => $"{d,8:0}{marks[i]}({d / Math.Max(1, baseline[i]),4:0.00}x)")));
                        }
                    }
                }
            }
            PathScenarios.Level = 999;
        }

        // ---- the endings, class against class ---------------------------------------------------------------------------

        /// <summary>
        ///     endings [runs] [pack=N] [id=STATS] [skill.Amount=...]: every ending of the four damage trees at 500, 750
        ///     and 999 (mastered there), each class alone with reach counted: damage per second, what the ending adds
        ///     to its own build ("+"), and where it stands against Might's best ending in the same fight ("vs").
        ///     "wildfire=BURN_BONUS:100%;BURN_SPREAD:100%" tries other numbers for an ending; "levels=500,999" other
        ///     levels; "sync=400": the fight at that level (kit, enemies, the tower's level sync) with the build of the
        ///     real level; "only=magic" one class; "twin.share=0.3", "twin.speed=0.2", "twin.strike=0.1", "twin.blow=0.4" other
        ///     dual wield numbers (the off-hand's share with all of Off-hand Mastery, the speed, Twin Strike's chance, its blow's share of a swing).
        /// </summary>
        public static void Endings(GearPicker allGear, int runs, string[] options)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var pack = 6;
            var sync = 0;
            var levels = new[] { 500, 750, 999 };
            string only = null;
            foreach (var o in options)
            {
                var eq = o.IndexOf('=');
                if (eq < 0) continue;
                var key = o.Substring(0, eq);
                var text = o.Substring(eq + 1);
                if (key == "pack") { pack = int.Parse(text); continue; }
                if (key == "sync") { sync = int.Parse(text); continue; }
                if (key == "twin.share") { PathScenarios.TryTwinShare = double.Parse(text, inv); Console.WriteLine("Trying " + o); continue; }
                if (key == "twin.speed") { PathScenarios.TryTwinSpeed = double.Parse(text, inv); Console.WriteLine("Trying " + o); continue; }
                if (key == "twin.strike") { PathScenarios.TryTwinStrike = double.Parse(text, inv); Console.WriteLine("Trying " + o); continue; }
                if (key == "twin.blow") { PathScenarios.TryTwinBlow = double.Parse(text, inv); Console.WriteLine("Trying " + o); continue; }
                if (key == "only") { only = text; continue; }
                if (key == "levels") { levels = text.Split(',').Select(int.Parse).ToArray(); continue; }
                var dot = key.IndexOf('.');
                var node = SkillTrees.Get(dot > 0 ? key.Substring(0, dot) : key);
                if (node == null) { Console.WriteLine("Unknown: " + o); continue; }
                if (dot < 0) { node.Passive = text; Console.WriteLine("Trying " + node.Name + ": " + text); continue; }
                var value = double.Parse(text, inv);
                switch (key.Substring(dot + 1).ToLowerInvariant())
                {
                    case "maxtargets": node.Active.MaxTargets = (int)value; break;
                    case "cooldown": node.Active.Cooldown = value; break;
                    case "amount": node.Active.Effects[0].Amount = value; break;
                    default: Console.WriteLine("Unknown: " + o); continue;
                }
                Console.WriteLine("Trying " + o);
            }
            var fights = new (string name, Action<PathScenarios.Setup> shape)[]
            {
                Fights[0],
                ("pack of " + pack, s => { s.Pack = pack; s.Health = 0.9; s.Offence = 0.25; }),
                Fights[2],
            };
            var gear = allGear.Standard();
            // (Might always: it is what the others are measured against)
            var classes = Classes.Where((c, i) => i == 0 || only == null || c.Name.IndexOf(only, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            Console.WriteLine($"The endings, class against class: damage per second, {runs} runs, reach counted. '+': over the same build with no ending. 'vs': against Might's best ending in that fight.");
            foreach (var level in levels)
            {
                PathScenarios.Level = sync > 0 ? Math.Min(sync, level) : level;
                PathScenarios.SkillLevel = level;
                Console.WriteLine();
                Console.WriteLine($"LEVEL {level}" + (sync > 0 && sync < level ? " synced to " + sync : "") + (level >= SkillTrees.MasteryLevel ? " (mastered: the ending's numbers x" + (1 + SkillTrees.MasteryBonus).ToString("0.00") + ")" : ""));
                Console.WriteLine($"  {"",-44}" + string.Join("", fights.Select(f => $"{f.name,26}")));
                var rows = new List<(string name, double[] dps, double[] plus)>();
                foreach (var c in classes)
                {
                    var (nodes, loadout) = Open(c, level);
                    var walk = c.Style != AttackStyle.Melee ? RangedWalk : MeleeWalk;
                    var pool = BossPool(gear, c, nodes, loadout, walk, runs);
                    var none = new double[fights.Length];
                    // a fighter with both melee trees has an ending of each: every pair
                    var ids = new List<string> { null };
                    if (c.Also.HasValue)
                        foreach (var a in SkillTrees.Capstones(c.Tree)) foreach (var b in SkillTrees.Capstones(c.Also.Value)) ids.Add(a.Id + ":1;" + b.Id);
                    else ids.AddRange(SkillTrees.Capstones(c.Tree).Select(n => n.Id));
                    foreach (var id in ids)
                    {
                        var dps = new double[fights.Length];
                        for (var f = 0; f < fights.Length; f++)
                        {
                            var setup = new PathScenarios.Setup { Name = c.Name, Style = c.Style, TwinBlades = c.Twin, Build = PathScenarios.Build(nodes, loadout, id) };
                            fights[f].shape(setup);
                            if (setup.Boss) setup.BossPool = pool;
                            setup.Arrival = walk;
                            setup.FirstArrival = setup.Arrival;
                            dps[f] = PathScenarios.Fight(gear, setup, runs, 11).Damage / setup.Seconds;
                        }
                        if (id == null) none = dps;
                        var label = id == null ? c.Name + ", no ending (" + CostOf(nodes) + " points)" : "  " + string.Join(" + ", id.Replace(":1", "").Split(';').Select(x => SkillTrees.Get(x).Name));
                        rows.Add((label, dps, dps.Select((d, f) => d / Math.Max(1, none[f])).ToArray()));
                    }
                }
                // Might's best ending in each fight (rows 1 to 3)
                var best = Enumerable.Range(0, fights.Length).Select(f => rows.Skip(1).Take(3).Max(r => r.dps[f])).ToArray();
                foreach (var (name, dps, plus) in rows)
                    Console.WriteLine($"  {name,-44}" + string.Join("", dps.Select((d, f) => $"{d,8:0} +{(plus[f] - 1) * 100,3:0}% vs {d / best[f],4:0.00}  ")));
            }
            PathScenarios.Level = 999;
            PathScenarios.SkillLevel = 0;
        }

        // ---- reach in a crowd -----------------------------------------------------------------------------------------

        public static void Crowd(GearPicker allGear, int runs)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var gear = allGear.Standard();
            const int level = 300;
            const double swing = 1.5, speed = 6.0, meleeReach = 2.4, rangedReach = 15.0, seconds = 300;
            Console.WriteLine($"Reach in a crowd: level {level}, no skill points, a group of thirds (melee, ranged, magic). Enemies appear one after another at a distance;");
            Console.WriteLine("each lives about 'life' seconds once the whole group strikes it. A style's share of the damage, 1.00 = an equal share.");
            Console.WriteLine($"{"group",6} {"distance",9} {"life",6} | {"melee",7} {"ranged",7} {"magic",7}");

            CombatSheet Player(AttackStyle style)
            {
                var kit = style == AttackStyle.Ranged ? gear.Ranged(level) : style == AttackStyle.Magic ? gear.Magic(level) : gear.Melee(level);
                var sheet = new CombatSheet { CombatLevel = level, MaxHealth = CombatMath.PlayerMaxHealth(level, kit.ArmorHealth), DefenseLevel = level, Armor = kit.ArmorPower, IsPlayer = true };
                var s = sheet.Style(style);
                s.DamageLevel = level; s.AimLevel = level;
                s.Power = style == AttackStyle.Ranged ? kit.RangedPower : style == AttackStyle.Magic ? kit.MagicPower : kit.WeaponPower;
                s.Accuracy = style == AttackStyle.Ranged ? kit.RangedAim : style == AttackStyle.Magic ? kit.MagicAim : kit.WeaponAim;
                kit.ApplyExtras(sheet);
                return sheet;
            }

            var styles = new[] { AttackStyle.Melee, AttackStyle.Ranged, AttackStyle.Magic };
            var sheets = styles.Select(Player).ToArray();
            var melee = gear.Melee(level);
            var enemy = new CombatSheet { CombatLevel = level, DefenseLevel = level, Armor = (int)(melee.ArmorPower * 0.75), MaxHealth = int.MaxValue };
            var random = new SeededCombatRandom(23);
            // a blow's average, to size the enemies' health by how long they should live
            var average = sheets.Select((s, i) => Enumerable.Range(0, 4000).Average(_ => (double)CombatMath.Attack(s, styles[i], enemy, random).Total)).ToArray();

            foreach (var group in new[] { 3, 9, 30, 90 })
            foreach (var distance in new[] { 8.0, 15.0, 25.0 })
            foreach (var life in new[] { 2.0, 5.0, 12.0 })
            {
                var perClass = group / 3;
                var groupDps = average.Sum(a => a * perClass / swing);
                var health = groupDps * life;
                var dealt = new double[3];
                for (var run = 0; run < runs; run++)
                {
                    // every fighter's next blow, and when it reaches the enemy that is out
                    var next = new double[group];
                    var time = 0.0;
                    var appeared = 0.0;
                    var left = health;
                    while (time < seconds)
                    {
                        // the next blow of anyone: when their swing is ready and they have reached the enemy that is out
                        // (the walk, then half a swing to land)
                        double When(int k) => Math.Max(next[k], appeared + Math.Max(0, distance - (k % 3 == 0 ? meleeReach : rangedReach)) / speed + swing / 2);
                        var who = 0;
                        var at = When(0);
                        for (var k = 1; k < group; k++)
                        {
                            var w = When(k);
                            if (w < at) { at = w; who = k; }
                        }
                        var style = who % 3;
                        time = at;
                        if (time >= seconds) break;
                        var hit = CombatMath.Attack(sheets[style], styles[style], enemy, random).Total;
                        var counted = Math.Min(hit, left);
                        dealt[style] += counted;
                        left -= hit;
                        next[who] = at + swing;
                        if (left <= 0)
                        {
                            appeared = time;
                            left = health;
                        }
                    }
                }
                var total = dealt.Sum();
                Console.WriteLine($"{group,6} {distance,7:0} m {life,4:0} s | {dealt[0] / total * 3,7:0.00} {dealt[1] / total * 3,7:0.00} {dealt[2] / total * 3,7:0.00}");
            }
        }

        // ---- points ---------------------------------------------------------------------------------------------------

        public static void Points()
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Console.WriteLine("Tiers open at the tree's skill level: " + string.Join(", ", SkillTrees.TierLevels.Select((l, i) => "tier " + i + " at " + l)) + ". An ending costs " + SkillTrees.CapstoneCost + ".");
            Console.WriteLine();
            Console.WriteLine($"{"Tree",-12} {"nodes",5} | " + string.Join(" ", Enumerable.Range(0, 4).Select(t => $"{"tier " + t,7}")) + $" | {"below",6} {"+ending",8}");
            foreach (SkillTree tree in Enum.GetValues(typeof(SkillTree)))
            {
                var nodes = SkillTrees.Of(tree).Where(n => !n.Capstone).ToList();
                if (nodes.Count == 0) continue;
                var byTier = Enumerable.Range(0, 4).Select(t => nodes.Where(n => n.Tier == t).Sum(n => n.Cost * n.MaxRank)).ToArray();
                var below = byTier.Sum();
                Console.WriteLine($"{tree,-12} {nodes.Count,5} | " + string.Join(" ", byTier.Select(c => $"{c,7}")) + $" | {below,6} {below + (SkillTrees.Capstones(tree).Count > 0 ? SkillTrees.CapstoneCost : 0),8}");
            }

            Console.WriteLine();
            Console.WriteLine("Points from combat levels (one pool; Taming and trade skills add their own on top):");
            Console.WriteLine($"{"level",6} | {"all 8 at it",12} | {"4 at it, 4 at a third",22} | {"3 at it, 5 at 1",16}");
            foreach (var level in new[] { 50, 100, 150, 200, 250, 300, 400, 500, 600, 750, 850, 999 })
            {
                var all = SkillTrees.EarnedPoints(level * 8);
                var four = SkillTrees.EarnedPoints(level * 4 + level / 3 * 4);
                var three = SkillTrees.EarnedPoints(level * 3 + 5);
                Console.WriteLine($"{level,6} | {all,12} | {four,22} | {three,16}");
            }
        }
    }
}
