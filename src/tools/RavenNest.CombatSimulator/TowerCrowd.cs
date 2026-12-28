using RavenNest.Combat;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.CombatSimulator
{
    /// <summary>
    ///     "tower crowd [fights] [31,41,42,51,53]": a guardian's fight against a crowd of players who are not alike, as a
    ///     stream's crowd is: a few at the part's sync level and many below it. The table "tower" fights with thirty
    ///     fresh synced players, which no stream has; the test crowd of the game (33 real characters of the development
    ///     database) took 5.5 to 8.3 minutes on floors 5 and 6 where thirty fresh players take 2 (2026-12-01).
    ///     Every player has their own sheet (their level's best melee gear, synced to the part), their own strength as
    ///     the game measures it (TowerPressure.Strength), and the fight's pressure comes from those strengths
    ///     (TowerPressure.Of), as in the game. Reported: the guardian's health, the wins, the minutes of a win, how many
    ///     were knocked out or recovering at a time (the fights' average, and the average of each fight's most), and
    ///     how many fights reached the guardian's enrage.
    ///     Not modelled: the walk to a guardian, players of other styles standing outside a slam, healers, pets, skill
    ///     trees, who holds the guardian (here: the strongest standing).
    /// </summary>
    public static partial class TowerScenarios
    {
        /// <summary>
        ///     The test crowd as skill levels (the 33 characters' combat levels of the crowd test, times 0.8: a combat
        ///     level of 1229 is a character at the skills' cap): four at the cap, eight between 380 and 650, and
        ///     twenty-one below, whose levels the test's output did not list (taken evenly from 60 to 360).
        /// </summary>
        public static int[] TestCrowd()
        {
            var levels = new List<int> { 983, 909, 871, 842, 648, 632, 582, 530, 522, 400, 386, 384 };
            for (var i = 0; i < 21; i++) levels.Add(360 - i * 15);
            return levels.ToArray();
        }

        /// <summary>A stream's crowd by where the live characters are (42% under 100, 20% at 100 to 249, 8% at 250 to 399, 19% at 400 to 949, 11% at 950 and up).</summary>
        public static int[] LiveCrowd(int players)
        {
            var levels = new List<int>();
            for (var i = 0; i < players; i++)
            {
                var q = (i + 0.5) / players;
                int level;
                if (q < 0.11) level = 999;
                else if (q < 0.30) level = (int)(949 - (q - 0.11) / 0.19 * 549);
                else if (q < 0.38) level = (int)(399 - (q - 0.30) / 0.08 * 149);
                else if (q < 0.58) level = (int)(249 - (q - 0.38) / 0.20 * 149);
                else level = (int)(99 - (q - 0.58) / 0.42 * 89);
                levels.Add(Math.Max(10, level));
            }
            return levels.ToArray();
        }

        public struct CrowdResult
        {
            public double Pressure, Heads, Won, Minutes, DownAverage, DownPeak, Enraged, Dealt;
            public int Health;
        }

        /// <summary>How the heads of a crowd are counted, to try rules before they go into TowerPressure: null is the rule's own.</summary>
        public static Func<IReadOnlyList<double>, int, double> TryPressure;

        public static CrowdResult Crowd(GearPicker gear, TowerFloorDefinition floor, int[] levels, int fights, int seed)
        {
            var sync = Tower.SyncLevel(floor.Number);
            var sheets = new List<CombatSheet>();
            var strengths = new List<double>();
            foreach (var level in levels)
            {
                var kit = gear.Melee(level);
                var p = Player(level, kit);
                Tower.Sync(p, floor.Number, kit.ArmorHealth);
                sheets.Add(p);
                strengths.Add(TowerPressure.Strength(p, AttackStyle.Melee, floor.Number));
            }
            // the strongest holds the guardian (the game's threat goes to who deals most)
            var order = Enumerable.Range(0, sheets.Count).OrderByDescending(i => strengths[i]).ToArray();
            var players = order.Select(i => sheets[i]).ToArray();
            var pressure = TryPressure != null ? TryPressure(strengths, Tower.BossGroup(floor)) : TowerPressure.Of(strengths, Tower.BossGroup(floor));
            var boss = Tower.Boss(floor, pressure);
            var sheet = boss.Sheet();
            var random = new SeededCombatRandom(seed);
            var result = new CrowdResult { Pressure = pressure, Heads = pressure * Tower.BossGroup(floor), Health = sheet.MaxHealth };
            // what the crowd deals to this guardian, in fresh synced players
            var fresh = TowerPressure.Fresh(floor.Number);
            var freshDealt = TowerPressure.Offense(fresh, AttackStyle.Melee, sheet);
            result.Dealt = freshDealt > 0 ? players.Sum(p => TowerPressure.Offense(p, AttackStyle.Melee, sheet)) / freshDealt : 0;
            var wins = 0;
            for (var f = 0; f < fights; f++)
            {
                var r = FightCrowd(players, floor, floor.Boss, sheet, boss.AttackInterval, random, pressure);
                result.DownAverage += r.DownAverage;
                result.DownPeak += r.DownPeak;
                if (r.Enraged) result.Enraged++;
                if (!r.Won) continue;
                wins++;
                result.Minutes += r.Time / 60;
            }
            result.Won = wins / (double)fights;
            result.Minutes = wins > 0 ? result.Minutes / wins : 0;
            result.DownAverage /= fights;
            result.DownPeak /= fights;
            result.Enraged /= fights;
            return result;
        }

        private struct CrowdFight
        {
            public bool Won, Enraged;
            public double Time, DownAverage, DownPeak;
        }

        // Fight, with a sheet for each player; the players in the order they hold the guardian
        private static CrowdFight FightCrowd(CombatSheet[] players, TowerFloorDefinition floor, TowerBoss def, CombatSheet boss, double bossSwing, ICombatRandom random, double pressure)
        {
            var n = players.Length;
            var swing = players.Select(p => PlayerSwing / CombatMath.Clamp(p.AttackSpeed, 0.2, CombatMath.MaxAttackSpeed)).ToArray();
            var health = players.Select(p => (double)p.MaxHealth).ToArray();
            var nextSwing = Enumerable.Range(0, n).Select(i => swing[i] * i / n).ToArray();
            var bossHealth = (double)boss.MaxHealth;
            var nextBoss = bossSwing;
            var swings = 0;
            var time = 0.0;
            var backAt = new double[n];
            var down = new bool[n];
            var addDef = Tower.Enemy(floor, floor.Enemies[0], pressure, true);
            var add = addDef.Sheet();
            var addsCount = TowerPressure.Helpers(def.AddsCount, floor.Floor, pressure);
            var adds = new List<(double Health, double Next)>();
            var calls = 0;
            var enraged = false;
            var enragedBoss = boss;
            var downTime = 0.0;
            var downPeak = 0;
            var last = 0.0;

            CrowdFight End(bool won)
            {
                return new CrowdFight { Won = won, Enraged = enraged, Time = time, DownAverage = time > 0 ? downTime / time : 0, DownPeak = downPeak };
            }

            while (time < Tower.BossTimeLimitSeconds)
            {
                if (!enraged && def.EnrageSeconds > 0 && time >= def.EnrageSeconds)
                {
                    enraged = true;
                    bossSwing *= def.EnrageInterval;
                    enragedBoss = boss.Copy();
                    enragedBoss.Melee.Power = (int)(boss.Melee.Power * def.EnragePower);
                    enragedBoss.Magic.Power = (int)(boss.Magic.Power * def.EnragePower);
                }
                for (var i = 0; i < n; ++i)
                {
                    if (health[i] > 0) continue;
                    if (!down[i])
                    {
                        down[i] = true;
                        backAt[i] = time + TowerRecovery.Seconds;
                    }
                    else if (time >= backAt[i])
                    {
                        down[i] = false;
                        health[i] = players[i].MaxHealth * TowerRecovery.ReturnHealth;
                        nextSwing[i] = time + TowerRecovery.WalkBackSeconds;
                    }
                }
                var downNow = 0;
                for (var i = 0; i < n; ++i) if (health[i] <= 0) downNow++;

                var who = -1;
                var when = nextBoss;
                for (var i = 0; i < n; ++i)
                {
                    if (health[i] <= 0) continue;
                    if (nextSwing[i] < when) { when = nextSwing[i]; who = i; }
                }
                var addWho = -1;
                for (var a = 0; a < adds.Count; ++a)
                {
                    if (adds[a].Health > 0 && adds[a].Next < when) { when = adds[a].Next; addWho = a; who = -1; }
                }
                // the time until then, with as many down as there were
                downTime += downNow * Math.Max(0, when - last);
                if (downNow > downPeak) downPeak = downNow;
                last = when;
                time = when;
                if (time >= Tower.BossTimeLimitSeconds) break;

                if (addWho >= 0)
                {
                    var target = random.Next() < 0.5 ? Array.FindIndex(health, h => h > 0) : RandomStanding(health, random);
                    if (target >= 0) health[target] -= CombatMath.Attack(add, addDef.Style, players[target], random).Total;
                    adds[addWho] = (adds[addWho].Health, time + addDef.AttackInterval);
                    if (health.All(h => h <= 0)) return End(false);
                    continue;
                }

                if (who >= 0)
                {
                    var addIndex = adds.FindIndex(x => x.Health > 0);
                    if (addIndex >= 0)
                    {
                        var hit = CombatMath.Attack(players[who], AttackStyle.Melee, add, random).Total;
                        adds[addIndex] = (adds[addIndex].Health - hit, adds[addIndex].Next);
                    }
                    else
                    {
                        bossHealth -= CombatMath.Attack(players[who], AttackStyle.Melee, boss, random).Total;
                        if (bossHealth <= 0) return End(true);
                        while (def.AddsAt != null && calls < def.AddsAt.Length && bossHealth <= boss.MaxHealth * def.AddsAt[calls])
                        {
                            calls++;
                            for (var a = 0; a < addsCount; ++a) adds.Add((add.MaxHealth, time + addDef.AttackInterval * (1 + a * 0.2)));
                        }
                    }
                    nextSwing[who] = time + swing[who];
                    continue;
                }

                swings++;
                var striker = enraged ? enragedBoss : boss;
                if (def.SlamEvery > 0 && swings % def.SlamEvery == 0)
                {
                    for (var i = 0; i < n; ++i)
                        if (health[i] > 0 && random.Next() < SlamReach) health[i] -= AreaBlow(CombatMath.Attack(striker, def.Style, players[i], random).Total * def.SlamShare, players[i], def.SlamShare);
                }
                else if (def.SpitEvery > 0 && swings % def.SpitEvery == 0)
                {
                    var tank = Array.FindIndex(health, h => h > 0);
                    var target = def.Shades > 0 ? tank : RandomStanding(health, random, tank);
                    if (target < 0) target = tank;
                    if (target >= 0) health[target] -= AreaBlow(CombatMath.Attack(striker, def.Style, players[target], random).Total * def.SpitShare, players[target], def.SpitShare);
                    // the arms: others stand on their lines too
                    for (var i = 0; def.Arms > 0 && i < n; ++i)
                        if (i != target && health[i] > 0 && random.Next() < TowerBoss.ArmsCatch) health[i] -= AreaBlow(CombatMath.Attack(striker, def.Style, players[i], random).Total * def.SpitShare, players[i], def.SpitShare);
                    // the sun: the one holding it, and those who did not make it to the shade
                    for (var i = 0; def.Shades > 0 && i < n; ++i)
                        if (i != target && health[i] > 0 && random.Next() < TowerBoss.ShadeMissed) health[i] -= AreaBlow(CombatMath.Attack(striker, def.Style, players[i], random).Total * def.SpitShare, players[i], def.SpitShare);
                }
                else
                {
                    var target = Array.FindIndex(health, h => h > 0);
                    if (target >= 0) health[target] -= CombatMath.Attack(striker, def.Style, players[target], random).Total;
                }
                if (health.All(h => h <= 0)) return End(false);
                nextBoss = time + bossSwing;
            }
            return End(false);
        }

        /// <summary>The share of a crowd a slam reaches (1: everyone standing, as "tower" has it for five).</summary>
        public static double SlamReach = 1;

        /// <summary>
        ///     The most a slam or a spit takes of a player's whole health for a whole blow's worth, to try ("CAP=0.3";
        ///     "CAP=10": none, as before 2026-12-01). Below 0: the rule's own (TowerPressure.AreaBlowHealth).
        /// </summary>
        public static double AreaCap = -1;

        private static double AreaBlow(double damage, CombatSheet player, double share) =>
            AreaCap < 0 ? TowerPressure.AreaBlow(damage, player.MaxHealth, share) : Math.Min(damage, player.MaxHealth * AreaCap * share);

        public static void RunCrowd(GearPicker gear, int fights, int[] steps)
        {
            var crowds = new (string Name, Func<TowerFloorDefinition, int[]> Levels)[]
            {
                // at the part's level in the best kit for it (what "tower" fights with), and level 999 players synced down:
                // alike by strength, but the level's own kit may resist a guardian's element where the top kit does not
                ("5 at level", f => Enumerable.Repeat(Tower.SyncLevel(f.Number), 5).ToArray()),
                ("30 at level", f => Enumerable.Repeat(Tower.SyncLevel(f.Number), 30).ToArray()),
                ("5 synced 999", f => Enumerable.Repeat(999, 5).ToArray()),
                ("10 synced 999", f => Enumerable.Repeat(999, 10).ToArray()),
                ("30 synced 999", f => Enumerable.Repeat(999, 30).ToArray()),
                ("test crowd (33)", f => TestCrowd()),
                ("live crowd (10)", f => LiveCrowd(10)),
                ("live crowd (30)", f => LiveCrowd(30)),
            };
            Console.WriteLine($"Tower guardians against crowds; {fights} fights a cell. heads: what the crowd counts as (fresh players); dealt: what it deals (fresh players); down: knocked out or recovering at a time, average / the fights' most; enr: fights that reached the enrage.");
            Console.WriteLine($"{"Part",-6} {"Guardian",-28} {"crowd",-16} {"heads",5} {"dealt",5} {"health",10} {"won",5} {"min",5} {"down",11} {"enr",4}");
            foreach (var step in steps)
            {
                var floor = Tower.Get(step);
                if (floor == null) continue;
                {
                    // what a slam takes of a fresh synced player's health, against a full group's guardian
                    var freshSheet = TowerPressure.Fresh(floor.Number);
                    var kitF = gear.Melee(Tower.SyncLevel(floor.Number));
                    var pf = Player(Tower.SyncLevel(floor.Number), kitF);
                    Tower.Sync(pf, floor.Number, kitF.ArmorHealth);
                    var bossOne = Tower.Boss(floor, 1).Sheet();
                    var rnd = new SeededCombatRandom(step);
                    var sum = 0.0; var most = 0.0;
                    for (var i = 0; i < 4000; i++) { var d = CombatMath.Attack(bossOne, floor.Boss.Style, pf, rnd).Total * floor.Boss.SlamShare; sum += d; if (d > most) most = d; }
                    Console.WriteLine($"{Tower.Short(step),-6} a slam on a fresh synced player ({pf.MaxHealth:N0} health): {sum / 4000 / pf.MaxHealth:P0} of it on average, {most / pf.MaxHealth:P0} at most; a plain blow {sum / 4000 / floor.Boss.SlamShare / pf.MaxHealth:P0}");
                }
                foreach (var (name, levels) in crowds)
                {
                    var l = levels(floor);
                    var r = Crowd(gear, floor, l, fights, step * 31 + l.Length);
                    Console.WriteLine($"{Tower.Short(step),-6} {(floor.IsFloorBoss ? "* " : "") + floor.Boss.Name,-28} {name,-16} {r.Heads,5:0.0} {r.Dealt,5:0.0} {r.Health,10:N0} {r.Won,5:P0} {r.Minutes,5:0.0} {r.DownAverage,5:0.0}/{r.DownPeak,5:0.0} {r.Enraged,4:P0}");
                }
            }
        }
    }
}
