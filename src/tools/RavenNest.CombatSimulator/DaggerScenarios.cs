using System;
using System.Collections.Generic;
using System.Linq;
using RavenNest.Combat;

namespace RavenNest.CombatSimulator
{
    /// <summary>
    ///     Daggers (the game's docs/daggers-design.md): what each way of holding melee weapons deals, on the same build
    ///     (the Precision tree's nodes that the level opens, no ending; Twin Blades from its level), against one enemy,
    ///     a pack of 6 and a boss; the threat each draws; a veteran synced down; and a stream's crowd with a third of
    ///     those who can dual wield on daggers.
    ///     dotnet run -c Release -- daggers [runs]
    /// </summary>
    public static class DaggerScenarios
    {
        private static readonly int[] Levels = { 50, 100, 200, 300, 500, 750, 999 };
        private const string Loadout = "sweeping-strike,thousand-cuts,flurry,expose-weakness";

        private enum Way { TwoHanded, SwordShield, DaggerShield, SwordPair, DaggerPair, SwordDagger, DaggerSword }

        private static readonly (Way Way, string Name)[] Ways =
        {
            (Way.TwoHanded, "two-hander"),
            (Way.SwordShield, "sword + shield"),
            (Way.DaggerShield, "dagger + shield"),
            (Way.SwordPair, "sword pair"),
            (Way.DaggerPair, "dagger pair"),
            (Way.SwordDagger, "sword + off-hand dagger"),
            (Way.DaggerSword, "dagger + off-hand sword"),
        };

        private static bool Paired(Way w) => w == Way.SwordPair || w == Way.DaggerPair || w == Way.SwordDagger || w == Way.DaggerSword;

        private static PathScenarios.Hands Hold(GearPicker gear, Way way, int level)
        {
            var sword = gear.Sword(level);
            var dagger = GearPicker.Dagger(sword);
            var kit = new Loadout();
            ItemData main, off = null;
            switch (way)
            {
                case Way.TwoHanded: main = gear.TwoHanded(level); break;
                case Way.SwordShield: main = sword; break;
                case Way.DaggerShield: main = dagger; break;
                case Way.SwordPair: main = sword; off = sword; break;
                case Way.DaggerPair: main = dagger; off = dagger; break;
                case Way.SwordDagger: main = sword; off = dagger; break;
                default: main = dagger; off = sword; break;
            }
            if (main != null) kit.Items.Add(main);
            kit.Items.AddRange(gear.MeleeArmor(level, way == Way.SwordShield || way == Way.DaggerShield));
            return new PathScenarios.Hands
            {
                Name = Ways.First(x => x.Way == way).Name, Kit = kit, OffHand = off,
                MainDagger = main == dagger, OffDagger = off != null && off == dagger,
            };
        }

        private static (string nodes, string loadout) Open(int level)
        {
            var open = SkillTrees.Of(SkillTree.Precision).Where(n => !n.Capstone && n.RequiredLevel <= level).ToList();
            return (string.Join(";", open.Select(n => n.Id + ":" + n.MaxRank)), string.Join(",", Loadout.Split(',').Where(id => open.Any(n => n.Id == id))));
        }

        /// <summary>The threat a fighter's damage counts for: a one-handed sword's 2.5 (not a dagger's), times 1 plus the THREAT stats, never under half.</summary>
        private static double ThreatOf(Way way, double share, double other = 0)
        {
            var mainDagger = way == Way.DaggerShield || way == Way.DaggerPair || way == Way.DaggerSword;
            var offDagger = way == Way.DaggerPair || way == Way.SwordDagger;
            var swordMain = way == Way.SwordShield || way == Way.SwordPair || way == Way.SwordDagger;
            var threat = Daggers.PairStats(mainDagger, offDagger, share).Threat + other;
            return (swordMain ? 2.5 : 1) * CombatMath.ThreatMultiplier(threat);
        }

        public static void Run(GearPicker allGear, int runs)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var gear = allGear.Standard();
            var twinLevel = SkillTrees.Get("twin-blades").RequiredLevel;
            var fights = new (string name, Action<PathScenarios.Setup> shape)[]
            {
                ("one", s => { s.Health = 0.9; s.Offence = 0.25; }),
                ("pack of 6", s => { s.Pack = 6; s.Health = 0.9; s.Offence = 0.25; }),
                ("boss", s => { s.Boss = true; s.Health = 0.9; s.Offence = 1; }),
            };
            Console.WriteLine($"Daggers: damage a second by how the weapons are held, {runs} runs, the Precision nodes the level opens (no ending), Twin Blades from {twinLevel}.");
            Console.WriteLine("Off-hand share with all of Off-hand Mastery 25% (the level's nodes decide), dagger power x" + Daggers.PowerShare + " (Elder x" + Daggers.ElderPowerShare + "), +" + Daggers.Speed * 100 + "% speed, " + Daggers.Threat * 100 + "% threat each.");
            var dps = new Dictionary<(int, Way, int), double>();
            foreach (var level in Levels)
            {
                PathScenarios.Level = level;
                PathScenarios.SkillLevel = 0;
                var (nodes, loadout) = Open(level);
                var build = PathScenarios.Build(nodes, loadout, null);
                // one boss for every way of holding: what a sword and a shield deal in 90 s
                var probe = new PathScenarios.Setup { Name = "probe", Build = build, Hold = Hold(gear, Way.SwordShield, level), Boss = true, BossPool = 1e12, Health = 0.9, Offence = 1 };
                var pool = PathScenarios.Fight(gear, probe, Math.Max(8, runs / 4), 7).Damage / probe.Seconds * 90;
                Console.WriteLine();
                var sword = gear.Sword(level);
                Console.WriteLine($"LEVEL {level}: {sword?.Name} ({sword?.WeaponPower}) and {GearPicker.Dagger(sword)?.Name} ({GearPicker.Dagger(sword)?.WeaponPower}), two-hander {gear.TwoHanded(level)?.Name} ({gear.TwoHanded(level)?.WeaponPower})");
                Console.WriteLine($"  {"",-26}" + string.Join("", fights.Select(f => $"{f.name,12}")));
                foreach (var (way, name) in Ways)
                {
                    if (Paired(way) && level < twinLevel) { Console.WriteLine($"  {name,-26}" + string.Join("", fights.Select(_ => $"{"-",12}"))); continue; }
                    var cells = new List<string>();
                    for (var f = 0; f < fights.Length; f++)
                    {
                        var setup = new PathScenarios.Setup { Name = name, Build = build, Hold = Hold(gear, way, level) };
                        fights[f].shape(setup);
                        if (setup.Boss) setup.BossPool = pool;
                        var d = PathScenarios.Fight(gear, setup, runs, 11).Damage / setup.Seconds;
                        dps[(level, way, f)] = d;
                        cells.Add($"{d,12:0}");
                    }
                    Console.WriteLine($"  {name,-26}" + string.Join("", cells));
                }
            }

            string Ratio(Way a, Way b, int f, int[] levels) => string.Join(" / ", levels.Select(l => dps.TryGetValue((l, a, f), out var x) && dps.TryGetValue((l, b, f), out var y) && y > 0 ? (x / y).ToString("0.00") : "-"));
            Console.WriteLine();
            Console.WriteLine("Ratios, level " + string.Join(" / ", Levels) + ":");
            foreach (var (a, b) in new[] { (Way.DaggerPair, Way.SwordPair), (Way.DaggerPair, Way.TwoHanded), (Way.SwordPair, Way.TwoHanded), (Way.DaggerShield, Way.SwordShield), (Way.SwordDagger, Way.SwordPair), (Way.DaggerSword, Way.SwordPair) })
            {
                for (var f = 0; f < fights.Length; f++)
                    Console.WriteLine($"  {Ways.First(x => x.Way == a).Name + " / " + Ways.First(x => x.Way == b).Name,-46} {fights[f].name,-10} {Ratio(a, b, f, Levels)}");
            }

            // a blow's max hit with everything held (the rest of the kit's power, the main hand, the off-hand's quarter)
            Console.WriteLine();
            Console.WriteLine("A blow's max hit against a sword pair's (all of Off-hand Mastery), level " + string.Join(" / ", Levels.Where(l => l >= twinLevel)) + ":");
            foreach (var (way, name) in Ways.Where(w => w.Way != Way.SwordPair))
            {
                var cells = Levels.Where(l => l >= twinLevel).Select(l =>
                {
                    double Hit(Way w)
                    {
                        var h = Hold(gear, w, l);
                        var power = h.Kit.WeaponPower + (h.OffHand != null ? (int)Math.Round(h.OffHand.WeaponPower * DualWield.MaxShare) : 0);
                        return CombatMath.MaxHit(l, power);
                    }
                    return (Hit(way) / Hit(Way.SwordPair)).ToString("0.00");
                });
                Console.WriteLine($"  {name,-26} {string.Join(" / ", cells)}");
            }

            // threat: what a second of damage counts for with an enemy, and the damage times it (two-hander = 1)
            Console.WriteLine();
            Console.WriteLine("Threat (the multiplier on the damage dealt; 'a second': damage a second times it, against the two-hander's, one enemy, level 999):");
            foreach (var (way, name) in Ways)
            {
                var t = ThreatOf(way, DualWield.MaxShare);
                var ratio = dps.TryGetValue((999, way, 0), out var d) && dps.TryGetValue((999, Way.TwoHanded, 0), out var two) ? d / two * t : 0;
                Console.WriteLine($"  {name,-26} x{t,4:0.00}   a second {ratio,4:0.00}");
            }
            Console.WriteLine($"  {"dagger pair + Nightfall",-26} x{ThreatOf(Way.DaggerPair, DualWield.MaxShare, -0.08),4:0.00}");
            Console.WriteLine($"  {"dagger pair + Nightfall + Gentle Presence",-26} x{ThreatOf(Way.DaggerPair, DualWield.MaxShare, -0.08 - 0.40),4:0.00} (the floor)");

            Synced(gear, runs, fights);
            PathScenarios.Level = 999;
            PathScenarios.SkillLevel = 0;

            foreach (var players in new[] { 20, 35 }) TowerScenarios.DaggerCrowd(allGear, players, Math.Max(4, runs / 2));
        }

        /// <summary>A level 999 veteran (its kit and build) synced down to a part's level: the sword pair against the dagger pair, with and without the daggers' scale on the cap.</summary>
        private static void Synced(GearPicker gear, int runs, (string name, Action<PathScenarios.Setup> shape)[] fights)
        {
            Console.WriteLine();
            Console.WriteLine("A level 999 veteran synced down (its own kit and build, Tower.CapGear at the level):");
            Console.WriteLine($"  {"",-34}" + string.Join("", fights.Select(f => $"{f.name,12}")));
            var (nodes, loadout) = Open(999);
            var build = PathScenarios.Build(nodes, loadout, null);
            foreach (var cap in new[] { 200, 300, 400 })
            {
                PathScenarios.Level = cap;
                PathScenarios.SkillLevel = 999;
                var probe = new PathScenarios.Setup { Name = "probe", Build = build, Hold = Hold(gear, Way.SwordPair, 999), CapAt = cap, Boss = true, BossPool = 1e12, Health = 0.9, Offence = 1 };
                var pool = PathScenarios.Fight(gear, probe, Math.Max(8, runs / 4), 7).Damage / probe.Seconds * 90;
                double[] Row(Way way, bool noFix)
                {
                    var row = new double[fights.Length];
                    for (var f = 0; f < fights.Length; f++)
                    {
                        var setup = new PathScenarios.Setup { Name = "synced", Build = build, Hold = Hold(gear, way, 999), CapAt = cap, NoDaggerSync = noFix };
                        fights[f].shape(setup);
                        if (setup.Boss) setup.BossPool = pool;
                        row[f] = PathScenarios.Fight(gear, setup, runs, 11).Damage / setup.Seconds;
                    }
                    return row;
                }
                var swords = Row(Way.SwordPair, false);
                var two = Row(Way.TwoHanded, false);
                var daggers = Row(Way.DaggerPair, false);
                var before = Row(Way.DaggerPair, true);
                Console.WriteLine($"  synced to {cap}: sword pair        " + string.Join("", swords.Select(d => $"{d,12:0}")));
                Console.WriteLine($"  synced to {cap}: two-hander        " + string.Join("", two.Select(d => $"{d,12:0}")));
                Console.WriteLine($"  synced to {cap}: dagger pair       " + string.Join("", daggers.Select((d, f) => $"{d,7:0} {d / swords[f],4:0.00}")));
                Console.WriteLine($"  synced to {cap}: without the scale " + string.Join("", before.Select((d, f) => $"{d,7:0} {d / swords[f],4:0.00}")));
            }
        }
    }

    public static partial class TowerScenarios
    {
        /// <summary>
        ///     A stream's crowd (LiveCrowd) at a tower guardian: everyone in the best melee kit of their level, then a third
        ///     of those who can dual wield on a dagger pair, then the same third on a sword pair (all of Off-hand Mastery,
        ///     no Twin Strike: the crowd has no builds). The guardian is held by whoever has the most threat (damage a
        ///     second times its multiplier, the sword's 2.5 too). Their share of the damage and of the threat.
        /// </summary>
        internal static void DaggerCrowd(GearPicker gear, int players, int fights)
        {
            var levels = LiveCrowd(players);
            var twinLevel = SkillTrees.Get("twin-blades").RequiredLevel;
            var standard = gear.Standard();
            // a part for the crowd's top: sync levels near 400, 750 and 999
            var steps = new List<int>();
            foreach (var want in new[] { 400, 750, 999 })
            {
                var best = -1;
                for (var s = 1; s <= 100; s++)
                {
                    var f = Tower.Get(s);
                    if (f == null) continue;
                    if (best < 0 || Math.Abs(Tower.SyncLevel(f.Number) - want) < Math.Abs(Tower.SyncLevel(Tower.Get(best).Number) - want)) best = s;
                }
                if (best > 0 && !steps.Contains(best)) steps.Add(best);
            }
            Console.WriteLine();
            Console.WriteLine($"A live crowd of {players} at tower guardians, {fights} fights a cell ({levels.Count(l => l >= twinLevel)} can dual wield; a third of those switch). share: their part of the crowd's damage / of its threat.");
            Console.WriteLine($"  {"Part",-6} {"crowd",-34} {"heads",5} {"won",5} {"min",5} {"down",5} {"share",13} {"holder",-28}");
            foreach (var step in steps)
            {
                var floor = Tower.Get(step);
                foreach (var variant in new[] { "everyone's best kit", "a third on dagger pairs", "a third on sword pairs" })
                {
                    var sheets = new List<CombatSheet>();
                    var names = new List<string>();
                    var switched = new List<bool>();
                    var ways = new List<DaggerScenarios_Way>();
                    var k = 0;
                    foreach (var level in levels)
                    {
                        var swap = variant != "everyone's best kit" && level >= twinLevel && (k++ % 3 == 0);
                        CombatSheet p;
                        DaggerScenarios_Way way;
                        if (!swap)
                        {
                            var kit = standard.Melee(level);
                            p = Player(level, kit);
                            Tower.Sync(p, floor.Number, kit.ArmorHealth);
                            var w = kit.Weapon;
                            way = w != null && w.Type == 2 ? DaggerScenarios_Way.SwordShield : DaggerScenarios_Way.Other;
                        }
                        else
                        {
                            var daggers = variant == "a third on dagger pairs";
                            var sword = standard.Sword(level);
                            var weapon = daggers ? GearPicker.Dagger(sword) : sword;
                            var kit = new Loadout();
                            kit.Items.Add(weapon);
                            kit.Items.AddRange(standard.MeleeArmor(level, false));
                            p = Player(level, kit);
                            p.Melee.Power += (int)Math.Round(weapon.WeaponPower * DualWield.MaxShare);
                            p.Melee.Accuracy += (int)Math.Round(weapon.WeaponAim * DualWield.MaxShare);
                            p.AttackSpeed = Math.Min(CombatMath.MaxAttackSpeed, p.AttackSpeed + DualWield.SpeedBonus + (daggers ? Daggers.Speed : 0));
                            if (daggers) p.ThreatMultiplier += Daggers.Threat;
                            p.OffHandShare = DualWield.MaxShare;
                            p.Daggers = daggers ? 2 : 0;
                            Tower.Sync(p, floor.Number, kit.ArmorHealth);
                            way = daggers ? DaggerScenarios_Way.DaggerPair : DaggerScenarios_Way.SwordPair;
                        }
                        sheets.Add(p);
                        ways.Add(way);
                        switched.Add(swap);
                        names.Add(level + " " + (way == DaggerScenarios_Way.DaggerPair ? "dagger pair" : way == DaggerScenarios_Way.SwordPair ? "sword pair" : way == DaggerScenarios_Way.SwordShield ? "sword" : "kit"));
                    }
                    var strengths = sheets.Select(p => TowerPressure.Strength(p, AttackStyle.Melee, floor.Number)).ToList();
                    var pressure = TowerPressure.Of(strengths, Tower.BossGroup(floor));
                    var boss = Tower.Boss(floor, pressure);
                    var target = boss.Sheet();
                    var dealt = sheets.Select(p => TowerPressure.Offense(p, AttackStyle.Melee, target)).ToArray();
                    var threat = dealt.Select((d, i) => d * (ways[i] == DaggerScenarios_Way.SwordShield || ways[i] == DaggerScenarios_Way.SwordPair ? 2.5 : 1)
                        * Math.Max(CombatMath.MinThreatMultiplier, sheets[i].ThreatMultiplier)).ToArray();
                    var order = Enumerable.Range(0, sheets.Count).OrderByDescending(i => threat[i]).ToArray();
                    var random = new SeededCombatRandom(step * 31 + players);
                    double won = 0, minutes = 0, down = 0;
                    for (var f = 0; f < fights; f++)
                    {
                        var r = FightCrowd(order.Select(i => sheets[i]).ToArray(), floor, floor.Boss, target, boss.AttackInterval, random, pressure);
                        down += r.DownAverage;
                        if (!r.Won) continue;
                        won++;
                        minutes += r.Time / 60;
                    }
                    var share = Enumerable.Range(0, sheets.Count).Where(i => switched[i]).ToArray();
                    var shareText = share.Length == 0 ? "-" : $"{share.Sum(i => dealt[i]) / dealt.Sum():P0} / {share.Sum(i => threat[i]) / threat.Sum():P0}";
                    Console.WriteLine($"  {Tower.Short(step),-6} {variant,-34} {pressure * Tower.BossGroup(floor),5:0.0} {won / fights,5:P0} {(won > 0 ? minutes / won : 0),5:0.0} {down / fights,5:0.0} {shareText,13} {names[order[0]],-28}");
                }
            }
        }

        private enum DaggerScenarios_Way { Other, SwordShield, SwordPair, DaggerPair }
    }
}
