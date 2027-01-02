using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Extensions;
using RavenNest.Combat;
using RavenNest.DataModels;
using RavenNest.Models;
using Skill = RavenNest.Models.Skill;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     The tower on the server (the game's docs/tower-design.md and docs/tower-worlds-proposal.md section 12): which
    ///     part each stream is on, the progress of the part's objectives, boss attempts, clears and their rewards.
    ///     Progress belongs to the stream (the streamer's user), like the village: everyone playing there climbs
    ///     together, and a part once cleared stays cleared. Players see floors with parts; here everything is a step
    ///     (a part's number through every floor: StreamTower.Floor, TowerClear.Floor), and RavenNest.Combat.Tower maps
    ///     between the two. The parts are RavenNest.Combat.Tower's, shared with the game, which reports what happens on
    ///     them; gathering is counted here from what the server sees the stream's players gather anyway.
    /// </summary>
    public class TowerManager
    {
        /// <summary>Kills one report may add to an objective: a game reports every few seconds, so more is a mistake.</summary>
        private const int MaxKillsPerReport = 500;

        /// <summary>Coins per step for each player in a won attempt; twice that for the world's first clear of the part.</summary>
        private const long CoinsPerFloor = 250;

        /// <summary>Village coins per step when a part is cleared.</summary>
        private const long VillageCoinsPerFloor = 1000;

        /// <summary>
        ///     Seconds between two finds of one objective at least: the game finds a hidden thing after minutes of
        ///     searching (Tower.FindSeconds), so finds any faster than this are not from a game playing by the rules.
        /// </summary>
        private const int MinFindSeconds = 45;

        /// <summary>Gathering rounds kept in memory before they are written to a stream's progress.</summary>
        private const int GatherFlush = 20;

        /// <summary>
        ///     Minutes a character counts as gathering for a part's objective after its last round for it: how many
        ///     of the stream's players gather sets what a round is worth (TowerPace.GatherWeight). A round comes about
        ///     every ten seconds, so this bridges a walk to the next spot or a full bag, not a change of task.
        /// </summary>
        private const double GathererMinutes = 2;

        /// <summary>The most heads a game's report is taken to have had on the part (a mistake beyond it).</summary>
        private const double MaxHeads = 500;

        /// <summary>The last hit on a floor boss: the achievement its title comes from (who gets it: Tower.LastHits).</summary>
        public const string LastHitAchievement = "finisher";

        private readonly GameData gameData;
        private readonly GameManager gameManager;
        private readonly object mutex = new object();
        private readonly ConcurrentDictionary<Guid, DateTime> lastClear = new ConcurrentDictionary<Guid, DateTime>();
        // a repeat kill's guard is per (session, boss): a boss rush wins a fight every half minute or so (TowerRush)
        private readonly ConcurrentDictionary<(Guid Session, int Floor), DateTime> lastRepeat = new ConcurrentDictionary<(Guid, int), DateTime>();
        private readonly Dictionary<(Guid Tower, string Objective), DateTime> lastFind = new Dictionary<(Guid, string), DateTime>();
        // gathering since the last write, per stream and skill (by the skill's name, as the objectives name them): the
        // rounds, and what they are worth together (each by how many of the stream's players were gathering then)
        private readonly Dictionary<Guid, Dictionary<string, (int Rounds, double Worth)>> gathered = new Dictionary<Guid, Dictionary<string, (int, double)>>();
        // who of a stream's players gathers for its part's objectives, and when they last did
        private readonly Dictionary<Guid, Dictionary<Guid, DateTime>> gatherers = new Dictionary<Guid, Dictionary<Guid, DateTime>>();
        private static readonly string[] SkillNames = Enum.GetNames(typeof(Skill));

        private readonly VillageDecorManager decorManager;

        public TowerManager(GameData gameData, GameManager gameManager, VillageDecorManager decorManager)
        {
            this.gameData = gameData;
            this.gameManager = gameManager;
            this.decorManager = decorManager;
            QuestTracker.Tower = this;
        }

        public TowerState GetState(SessionToken token)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return null;
            // the tower's keepsakes for the village, for a stream that beat a floor before they came: looked at once
            // for each count of floors (the state is asked for often)
            var beaten = FloorsBeaten(session.UserId);
            if (beaten > 0 && (!keepsakes.TryGetValue(session.UserId, out var seen) || seen < beaten))
            {
                keepsakes[session.UserId] = beaten;
                decorManager.UnlockForTower(session.Id, beaten);
            }
            return State(session.UserId);
        }

        private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, int> keepsakes = new System.Collections.Concurrent.ConcurrentDictionary<Guid, int>();

        /// <summary>How many floors' bosses a stream has beaten (the steps below its climb's that are a floor's last).</summary>
        private int FloorsBeaten(Guid userId)
        {
            int climb;
            lock (mutex) climb = GetOrCreate(userId).Floor;
            var beaten = 0;
            for (var step = 1; step < climb; step++) if (Tower.IsFloorBoss(step)) beaten++;
            return beaten;
        }

        /// <summary>
        ///     Development only (TowerController.DevStep, which answers on a Development server alone): the calling
        ///     stream's climb put on a step with that part's progress cleared, so a floor can be played without
        ///     climbing to it. Nothing is paid and no clear is recorded.
        /// </summary>
        public TowerState DevSetStep(SessionToken token, int step)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return null;
            lock (mutex)
            {
                var tower = GetOrCreate(session.UserId);
                tower.Floor = Math.Max(1, Math.Min(Tower.TopFloor, step));
                tower.Progress = null;
                tower.Attempts = 0;
                gathered.Remove(tower.Id);
                gatherers.Remove(tower.Id);
                tower.Updated = DateTime.UtcNow;
            }
            return State(session.UserId);
        }

        /// <summary>
        ///     What happened on the stream's part since the game's last report, as counts ("defeat-hall-goblin:3;kills:5;
        ///     find-boots:1;heads:500"): kills per kill objective, every kill (gather objectives count them too), hidden
        ///     things found, and the heads that were on the part as the kills fell. Each kill is worth more with few
        ///     heads on the part and less with many (TowerPace.KillWeight; 1 when the game does not say); what is not a
        ///     whole kill yet is kept with the progress. A report from any other part (an old part, a stale report)
        ///     counts for nothing.
        /// </summary>
        public TowerState AddProgress(SessionToken token, int floor, string counts)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return null;
            lock (mutex)
            {
                var tower = GetOrCreate(session.UserId);
                var definition = Tower.Get(tower.Floor);
                if (definition == null || floor != tower.Floor) return State(session.UserId);

                var report = Tower.ParseCounts(counts);
                // hidden things are found minutes apart: a find too soon after the last waits for a later report
                var now = DateTime.UtcNow;
                foreach (var q in definition.Objectives)
                {
                    if (q.Kind != TowerObjectiveKind.Find || !report.TryGetValue(q.Id, out var n) || n <= 0) continue;
                    if (lastFind.TryGetValue((tower.Id, q.Id), out var last) && (now - last).TotalSeconds < MinFindSeconds) report.Remove(q.Id);
                }

                var progress = Tower.ParseProgress(definition, tower.Progress);
                var fractions = Tower.ParseFractions(tower.Progress);
                var before = new Dictionary<string, int>(progress);
                var changed = TakeGathered(tower, definition, progress, fractions);
                // a game from before the gates (v0.9.7) has none to bring the sigils from: they count as brought, so
                // its climb never stops at a fifth part
                if (!HasGates(token)) changed |= Tower.AddGateItems(definition, progress, int.MaxValue / 2) > 0;
                // what a kill is worth: by the heads the game counted on the part as the kills fell
                var weight = report.TryGetValue(Tower.Heads, out var heads) && heads > 0
                    ? TowerPace.KillWeight(definition.Floor, Math.Min(MaxHeads, heads / 100.0)) : 1;
                changed |= Tower.AddReport(definition, progress, report, MaxKillsPerReport, fractions, weight);
                if (changed)
                {
                    foreach (var q in definition.Objectives)
                        if (q.Kind == TowerObjectiveKind.Find && progress[q.Id] > before[q.Id]) lastFind[(tower.Id, q.Id)] = now;
                    tower.Progress = Tower.FormatProgress(progress, fractions);
                    tower.Updated = now;
                    gameData.Touch();
                }
                return State(session.UserId);
            }
        }

        /// <summary>
        ///     A gathering round by a character (QuestTracker.Gathered, on whatever thread the task processors run): when
        ///     the part of the stream it plays on has a gather objective for the skill, it counts: one with two of the
        ///     stream's players gathering for the part, more for a lone gatherer, less for a crowd
        ///     (TowerPace.GatherWeight, by who gathered for it in the last <see cref="GathererMinutes"/> minutes; fixed as
        ///     the round is made, so nothing is gained by stopping or starting). Counted, never taken: the character
        ///     keeps what it gathered. Kept in memory and written every few rounds, and whenever the stream's progress is
        ///     read or changed.
        /// </summary>
        internal void Gathered(Character character, Skill skill)
        {
            var stream = character?.UserIdLock;
            if (stream == null) return;
            var tower = gameData.GetStreamTower(stream.Value);
            if (tower == null) return;
            var definition = Tower.Get(tower.Floor);
            var index = (int)skill;
            if (definition == null || index < 0 || index >= SkillNames.Length) return;
            var name = SkillNames[index];
            if (!Tower.Gathers(definition, name)) return;
            lock (mutex)
            {
                // who gathers for the part now: this character, and whoever did in the last minutes
                var now = DateTime.UtcNow;
                if (!gatherers.TryGetValue(tower.Id, out var who)) gatherers[tower.Id] = who = new Dictionary<Guid, DateTime>();
                who[character.Id] = now;
                var active = 0;
                List<Guid> gone = null;
                foreach (var kv in who)
                {
                    if ((now - kv.Value).TotalMinutes <= GathererMinutes) active++;
                    else (gone ??= new List<Guid>()).Add(kv.Key);
                }
                if (gone != null) foreach (var id in gone) who.Remove(id);

                if (!gathered.TryGetValue(tower.Id, out var counts)) gathered[tower.Id] = counts = new Dictionary<string, (int, double)>();
                counts.TryGetValue(name, out var n);
                counts[name] = (n.Rounds + 1, n.Worth + TowerPace.GatherWeight(active));
                if (n.Rounds + 1 < GatherFlush) return;
                var progress = Tower.ParseProgress(definition, tower.Progress);
                var fractions = Tower.ParseFractions(tower.Progress);
                if (!TakeGathered(tower, definition, progress, fractions)) return;
                tower.Progress = Tower.FormatProgress(progress, fractions);
                tower.Updated = now;
                gameData.Touch();
            }
        }

        // the rounds kept in memory go into the progress (the caller holds the lock and saves when this is true)
        private bool TakeGathered(StreamTower tower, TowerFloorDefinition definition, Dictionary<string, int> progress, Dictionary<string, double> fractions)
        {
            if (!gathered.TryGetValue(tower.Id, out var counts) || counts.Count == 0) return false;
            var changed = false;
            foreach (var kv in counts) changed |= Tower.AddGathered(definition, progress, kv.Key, kv.Value.Worth, fractions);
            counts.Clear();
            return changed;
        }

        /// <summary>
        ///     Kills per character and kind on any part of the tower, for the characters' own quests
        ///     (QuestTracker.TowerKills): characters of this session only, each count capped like a part's report.
        /// </summary>
        public void AddCharacterKills(SessionToken token, TowerKillReport report)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null || report == null) return;
            var characters = gameData.GetActiveSessionCharacters(session);
            foreach (var k in (report.Kills ?? Array.Empty<TowerCharacterKills>()).Take(1000))
            {
                if (k == null || k.Count <= 0 || string.IsNullOrEmpty(k.Kind)) continue;
                var character = characters.FirstOrDefault(c => c.Id == k.CharacterId);
                if (character == null) continue;
                QuestTracker.TowerKills(character, k.Kind, Math.Min(MaxKillsPerReport, k.Count));
            }

            // knocked out by a guardian: only the stream's own part counts (Nibbles is the first part's, for the hidden "nibbled")
            var floor = GetOrCreate(session.UserId).Floor;
            foreach (var f in (report.Falls ?? Array.Empty<TowerCharacterFall>()).Take(200))
            {
                if (f == null || f.Floor != floor) continue;
                var character = characters.FirstOrDefault(c => c.Id == f.CharacterId);
                if (character != null) QuestTracker.TowerFell(character, f.Floor);
            }
        }

        /// <summary>A boss attempt starts on the stream's part: counted, if the part's objectives are done.</summary>
        public TowerState BossStarted(SessionToken token, int floor)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return null;
            lock (mutex)
            {
                var tower = GetOrCreate(session.UserId);
                var definition = Tower.Get(tower.Floor);
                if (definition != null && floor == tower.Floor && Tower.ObjectivesDone(definition, Progress(tower, definition)))
                {
                    tower.Attempts++;
                    tower.Updated = DateTime.UtcNow;
                    gameData.Touch();
                }
                return State(session.UserId);
            }
        }

        /// <summary>A clear this soon after the last one of the session (a first clear) or of the same boss (any clear) is refused.</summary>
        private static readonly TimeSpan ClearGuard = TimeSpan.FromSeconds(30);

        /// <summary>
        ///     The stream beat its part's guardian: the part is cleared, the next one opens, and everyone who took part
        ///     (in the session) gets coins and a chest. A mini boss pays the usual; a floor boss (the last part of a
        ///     floor) is the world first that is announced, opens the next floor and gives whoever landed the last blow
        ///     their title. Refused when it is not the stream's part or its objectives are not done.
        /// </summary>
        public TowerClearResult BossWon(SessionToken token, int floor, TowerClearReport report)
        {
            if (report == null || report.Id == Guid.Empty) return BossWonOnce(token, floor, report);
            foreach (var old in answered.Where(x => DateTime.UtcNow - x.Value.At > AnswersKept).Select(x => x.Key).ToList()) answered.TryRemove(old, out _);
            // the game tries again when it gets no answer (a restart here, a lost connection): the same win gets the same answer
            var key = (token.SessionId, report.Id);
            var answer = answered.GetOrAdd(key, _ => (DateTime.UtcNow, new Lazy<TowerClearResult>(() => BossWonOnce(token, floor, report)))).Answer;
            try
            {
                return answer.Value;
            }
            catch
            {
                answered.TryRemove(key, out _);
                throw;
            }
        }

        private static readonly TimeSpan AnswersKept = TimeSpan.FromMinutes(15);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<(Guid Session, Guid Report), (DateTime At, Lazy<TowerClearResult> Answer)> answered = new();

        private TowerClearResult BossWonOnce(SessionToken token, int floor, TowerClearReport report)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return new TowerClearResult { Message = "No game session." };
            // the same boss twice within 30 s is a report sent twice, whichever it is; a first clear also waits 30 s after
            // any clear of the session (checked below, once it is known to be one)
            if (lastRepeat.TryGetValue((session.Id, floor), out var lastSame) && DateTime.UtcNow - lastSame < ClearGuard)
                return new TowerClearResult { Message = "That boss fell moments ago.", State = State(session.UserId) };

            var characterIds = (report?.Characters ?? Array.Empty<Guid>()).Distinct().ToArray();
            TowerClear clear;
            bool partFirst;
            bool streamFirst;
            bool floorBoss;
            bool repeat;
            double pressure;
            var sessionCharacters = gameData.GetActiveSessionCharacters(session);
            // only characters of this session count, for the rewards and for the last blow
            var ids = characterIds.Where(id => sessionCharacters.Any(c => c.Id == id)).ToArray();
            Guid[] lastHits;
            double? seconds;
            double streamBest, worldBest;
            (string Name, double Dps, double Best)? dpsRecord = null;
            lock (mutex)
            {
                var tower = GetOrCreate(session.UserId);
                // a boss the stream has beaten fights again once it is back (TowerRepeat); else only the stream's own part
                repeat = floor >= 1 && floor < tower.Floor && Tower.Get(floor) != null;
                var definition = Tower.Get(floor);
                if (!repeat && lastClear.TryGetValue(session.Id, out var last) && DateTime.UtcNow - last < ClearGuard)
                    return new TowerClearResult { Message = "A part was cleared moments ago.", State = State(session.UserId) };
                if (repeat)
                {
                    var left = BossBackIn(tower, floor, DateTime.UtcNow);
                    if (left < 0)
                        return new TowerClearResult { Message = "The stream has not beaten that boss yet.", State = State(session.UserId) };
                    if (left > 0)
                        return new TowerClearResult { Message = "That boss is not back yet (" + TowerRepeat.Wait(left) + ").", State = State(session.UserId) };
                }
                else
                {
                    if (definition == null || floor != tower.Floor)
                        return new TowerClearResult { Message = "That is not the part the stream is on.", State = State(session.UserId) };
                    if (!Tower.ObjectivesDone(definition, Progress(tower, definition)))
                        return new TowerClearResult { Message = "The part's objectives are not done.", State = State(session.UserId) };
                }

                floorBoss = definition.IsFloorBoss;
                partFirst = !gameData.GetTowerClears().Any(x => x.Floor == floor);
                // the stream's own first clear of the part (a repeat kill never is)
                streamFirst = !repeat && !gameData.GetTowerClears(session.UserId).Any(x => x.Floor == floor);
                var strength = report != null && report.Strength > 0 ? CombatMath.Clamp(report.Strength, TowerPressure.MinStrength, TowerPressure.MaxStrength) : TowerPressure.MinStrength;
                pressure = TowerPressure.Of(ids.Length, strength, Tower.BossGroup(definition));
                lastHits = floorBoss ? Tower.LastHits(report?.LastHits, ids, Tower.MaxLastHits) : Array.Empty<Guid>();
                // the records before this fight: the stream's and the world's fastest kill of the boss
                seconds = report != null ? TowerRepeat.RecordSeconds(report.Seconds) : null;
                streamBest = Best(gameData.GetTowerClears(session.UserId), floor)?.Seconds ?? 0;
                worldBest = Best(gameData.GetTowerClears(), floor)?.Seconds ?? 0;
                clear = new TowerClear
                {
                    Id = Guid.NewGuid(),
                    UserId = session.UserId,
                    Floor = floor,
                    Cleared = DateTime.UtcNow,
                    Players = ids.Length,
                    Attempts = repeat ? 1 : Math.Max(1, tower.Attempts),
                    Strength = strength,
                    LastHitCharacterId = lastHits.Length > 0 ? lastHits[0] : (Guid?)null,
                    Seconds = seconds,
                    Repeat = repeat ? true : (bool?)null,
                };
                gameData.Add(clear);
                dpsRecord = AddFighters(clear, report, ids, sessionCharacters);

                if (repeat)
                {
                    // fought again: the stream stays where it is; a scroll's call is used up
                    tower.BossCalled = WithoutStep(tower.BossCalled, floor);
                }
                else
                {
                    tower.Floor = floor + 1;
                    tower.Progress = null;
                    tower.Attempts = 0;
                    gathered.Remove(tower.Id);
                    gatherers.Remove(tower.Id);
                }
                tower.Updated = DateTime.UtcNow;
                lastClear[session.Id] = DateTime.UtcNow;
                lastRepeat[(session.Id, floor)] = DateTime.UtcNow;
            }

            // the rewards: coins for each player, a chest from the dungeon table by the step (step 10's tier is epic),
            // two items from a floor boss and from every fifth part; the village gets its share. A repeat kill pays
            // less (TowerRepeat): half the coins, a quarter of the village's, one item for half the players, rarely gear
            var coins = CoinsPerFloor * floor * (partFirst ? 2 : 1);
            if (repeat) coins = (long)Math.Round(coins * TowerRepeat.CoinShare);
            foreach (var id in ids)
            {
                var character = sessionCharacters.FirstOrDefault(c => c.Id == id);
                if (character == null) continue;
                var resources = gameData.GetResources(character);
                if (resources != null) resources.Coins += coins;
            }
            var village = gameData.GetVillageBySession(session);
            var villageResources = village != null ? gameData.GetResources(village.ResourcesId) : null;
            if (villageResources != null) villageResources.Coins += (long)Math.Round(VillageCoinsPerFloor * floor * (repeat ? TowerRepeat.VillageShare : 1));

            // the characters' own quests count the clear (the towns' chains), the climber keeps the highest step
            var fought = new List<DataModels.Character>();
            foreach (var id in ids)
            {
                var character = sessionCharacters.FirstOrDefault(c => c.Id == id);
                if (character == null) continue;
                QuestTracker.TowerCleared(character, floor);
                fought.Add(character);
            }
            // and the stream's own quest, once for the fight
            QuestTracker.TowerBossBeaten(fought);

            // the last blow on a floor boss: a title, nothing else (cosmetic, so nobody fights over it)
            foreach (var id in lastHits)
            {
                var character = sessionCharacters.FirstOrDefault(c => c.Id == id);
                if (character != null) QuestTracker.TowerLastHit(character);
            }

            // and each one's part in this stream's climb, for the stone at the tower's foot
            RecordClimbers(session.UserId, ids, floor, lastHits);

            var tier = Math.Min(4, (floor - 1) / 3);
            var rewards = repeat
                ? gameManager.RollTowerChest(session, tier, ids, TowerRepeat.ChestItems, TowerRepeat.ChestChance)
                : gameManager.RollTowerChest(session, tier, ids, Tower.ChestItems(floor));
            // and class gear made for the part, with a gem of the floor's element in it (RavenNest.Combat.TowerLoot):
            // everyone who fought on the stream's first clear of the part
            var gear = gameManager.RollTowerGear(session, floor, ids, streamFirst);
            if (gear.Length > 0) rewards = rewards.Concat(gear).ToArray();
            // and the guardian's own trophies, if it has any (the Gardener's Dark Fortress pieces)
            var trophies = gameManager.RollTowerTrophies(session, floor, ids, streamFirst);
            if (trophies.Length > 0) rewards = rewards.Concat(trophies).ToArray();
            // and the Legendaries (docs/legendary-design.md): worn ones awaken, a guardian on the top floors may give one
            var legends = gameManager.TowerBossFell(session, floor, ids, !repeat || Random.Shared.NextDouble() < TowerRepeat.RareShare);
            if (legends.Length > 0) rewards = rewards.Concat(legends).ToArray();
            // and now and then a Tower Boss Scroll, to call a beaten boss back at once
            var scrolls = gameManager.RollTowerScrolls(session, ids, TowerRepeat.ScrollChance);
            if (scrolls.Length > 0) rewards = rewards.Concat(scrolls).ToArray();
            // and the floor's keepsakes for the village when its boss fell (VillageDecorManager.UnlockForTower)
            var decor = Array.Empty<string>();
            if (floorBoss)
            {
                var beaten = FloorsBeaten(session.UserId);
                decor = decorManager.UnlockForTower(session.Id, beaten);
                keepsakes[session.UserId] = beaten;
            }
            gameData.Touch();

            return new TowerClearResult
            {
                Success = true,
                Floor = floor,
                FloorBoss = floorBoss,
                WorldFirst = floorBoss && partFirst,
                PartFirst = partFirst,
                Coins = coins,
                Rewards = rewards,
                Decor = decor,
                LastHitBy = lastHits,
                Pressure = pressure,
                Repeat = repeat,
                Seconds = seconds ?? 0,
                StreamBest = streamBest,
                StreamRecord = seconds != null && streamBest > 0 && seconds.Value < streamBest,
                WorldBest = worldBest,
                WorldRecord = seconds != null && (worldBest <= 0 || seconds.Value < worldBest),
                DpsRecord = dpsRecord != null,
                DpsRecordName = dpsRecord?.Name,
                DpsRecordValue = dpsRecord?.Dps ?? 0,
                DpsRecordBest = dpsRecord?.Best ?? 0,
                BackIn = (int)TowerRepeat.Respawn(floor).TotalSeconds,
                State = State(session.UserId),
            };
        }

        // ---- the records (v0.9.8.2a; Luan on Discord, 2026-12-03) ----------------------------------------------------

        /// <summary>The highest damage per second on each step, from the fights kept so far (built at first use).</summary>
        private Dictionary<int, double> bestDps;

        /// <summary>A fighter's damage per second in a fight.</summary>
        public static double Dps(long damage, double seconds) => seconds > 0 ? Math.Round(damage / seconds, 1) : 0;

        /// <summary>
        ///     Keeps each fighter's numbers of a timed won fight (the game's meter: damage, healing, taken) for the
        ///     website's records, and returns the fighter who did the most damage per second anyone has on this boss, with
        ///     the record before it; null when nobody did. Only characters of the clear count, each once; a fight
        ///     without a time (an old game, a report that cannot be right) keeps nothing. Called under the mutex.
        /// </summary>
        private (string Name, double Dps, double Best)? AddFighters(TowerClear clear, TowerClearReport report, Guid[] ids, IReadOnlyList<DataModels.Character> sessionCharacters)
        {
            if (clear.Seconds == null || clear.Seconds.Value <= 0 || report?.Fighters == null || report.Fighters.Length == 0) return null;
            if (bestDps == null)
            {
                bestDps = new Dictionary<int, double>();
                foreach (var f in gameData.GetTowerClearFighters())
                {
                    var d = Dps(f.Damage, f.Seconds);
                    if (!bestDps.TryGetValue(f.Floor, out var b) || d > b) bestDps[f.Floor] = d;
                }
            }
            bestDps.TryGetValue(clear.Floor, out var before);
            var seen = new HashSet<Guid>();
            DataModels.TowerClearFighter top = null;
            foreach (var f in report.Fighters)
            {
                if (f == null || !ids.Contains(f.CharacterId) || !seen.Add(f.CharacterId)) continue;
                if (f.Damage < 0 || f.Healing < 0 || f.Taken < 0) continue;
                var row = new DataModels.TowerClearFighter
                {
                    Id = Guid.NewGuid(),
                    ClearId = clear.Id,
                    UserId = clear.UserId,
                    CharacterId = f.CharacterId,
                    Floor = clear.Floor,
                    Damage = f.Damage,
                    Healing = f.Healing,
                    Taken = f.Taken,
                    Seconds = clear.Seconds.Value,
                    Cleared = clear.Cleared,
                };
                gameData.Add(row);
                if (top == null || row.Damage > top.Damage) top = row;
            }
            if (top == null) return null;
            var dps = Dps(top.Damage, top.Seconds);
            if (dps <= 0 || dps <= before) return null;
            bestDps[clear.Floor] = dps;
            var name = sessionCharacters.FirstOrDefault(c => c.Id == top.CharacterId)?.Name ?? gameData.GetCharacter(top.CharacterId)?.Name;
            return (name, dps, before);
        }

        /// <summary>One kill on a records board: its time, stream, group and team.</summary>
        public sealed class RecordKill
        {
            public double Seconds { get; set; }
            public DateTime Cleared { get; set; }
            public string Stream { get; set; }
            public int Players { get; set; }
            public bool Repeat { get; set; }
            /// <summary>The team, the most damage first: the character's name and id, and its damage per second.</summary>
            public List<RecordFighter> Team { get; set; } = new List<RecordFighter>();
        }

        public sealed class RecordFighter
        {
            public Guid CharacterId { get; set; }
            public string Name { get; set; }
            public string Stream { get; set; }
            public double Dps { get; set; }
            public long Damage { get; set; }
            public long Healing { get; set; }
            public double Seconds { get; set; }
            public DateTime Cleared { get; set; }
        }

        /// <summary>A boss's boards: the fastest kills with their teams and the highest damage per second.</summary>
        public sealed class RecordBoard
        {
            public int Step { get; set; }
            public List<RecordKill> Fastest { get; set; } = new List<RecordKill>();
            public List<RecordFighter> TopDps { get; set; } = new List<RecordFighter>();
        }

        private Dictionary<int, RecordBoard> boards;
        private DateTime boardsMade;

        /// <summary>
        ///     Every boss's records from the fights kept since v0.9.8.2a (the website's /tower/records): the ten fastest
        ///     kills and the ten highest damage per second (a character once per board), repeat kills too, in any group
        ///     size (shown, not grouped: the owner, 2026-12-03). Made at most once a minute.
        /// </summary>
        public IReadOnlyDictionary<int, RecordBoard> Records(int size = 10)
        {
            var now = DateTime.UtcNow;
            var made = boards;
            if (made != null && now - boardsMade < TimeSpan.FromMinutes(1)) return made;
            var result = new Dictionary<int, RecordBoard>();
            var names = new Dictionary<Guid, string>();
            string CharacterName(Guid id)
            {
                if (!names.TryGetValue(id, out var n)) names[id] = n = gameData.GetCharacter(id)?.Name ?? "?";
                return n;
            }
            var streams = new Dictionary<Guid, string>();
            string StreamName(Guid userId)
            {
                if (!streams.TryGetValue(userId, out var n))
                {
                    var user = gameData.GetUser(userId);
                    streams[userId] = n = user?.DisplayName ?? user?.UserName ?? "?";
                }
                return n;
            }
            foreach (var byStep in gameData.GetTowerClearFighters().GroupBy(f => f.Floor))
            {
                var board = new RecordBoard { Step = byStep.Key };
                RecordFighter Fighter(DataModels.TowerClearFighter f) => new RecordFighter
                {
                    CharacterId = f.CharacterId, Name = CharacterName(f.CharacterId), Stream = StreamName(f.UserId),
                    Dps = Dps(f.Damage, f.Seconds), Damage = f.Damage, Healing = f.Healing, Seconds = f.Seconds, Cleared = f.Cleared,
                };
                foreach (var kill in byStep.GroupBy(f => f.ClearId)
                    .Select(g => g.ToList())
                    .OrderBy(g => g[0].Seconds).ThenBy(g => g[0].Cleared).Take(size))
                {
                    var c = gameData.GetTowerClears(kill[0].UserId).FirstOrDefault(x => x.Id == kill[0].ClearId);
                    board.Fastest.Add(new RecordKill
                    {
                        Seconds = kill[0].Seconds,
                        Cleared = kill[0].Cleared,
                        Stream = StreamName(kill[0].UserId),
                        Players = c?.Players ?? kill.Count,
                        Repeat = c?.Repeat == true,
                        Team = kill.OrderByDescending(f => f.Damage).Select(Fighter).ToList(),
                    });
                }
                board.TopDps = byStep.GroupBy(f => f.CharacterId)
                    .Select(g => g.OrderByDescending(f => Dps(f.Damage, f.Seconds)).First())
                    .OrderByDescending(f => Dps(f.Damage, f.Seconds)).ThenBy(f => f.Cleared)
                    .Take(size).Select(Fighter).ToList();
                result[byStep.Key] = board;
            }
            boards = result;
            boardsMade = now;
            return result;
        }

        // ---- fighting a beaten boss again (RavenNest.Combat.TowerRepeat) --------------------------------------------

        /// <summary>The fastest timed kill among these clears of a step, or null.</summary>
        private static TowerClear Best(IReadOnlyList<TowerClear> clears, int step)
        {
            TowerClear best = null;
            foreach (var c in clears)
            {
                if (c.Floor != step || c.Seconds == null || c.Seconds.Value <= 0) continue;
                if (best == null || c.Seconds.Value < best.Seconds.Value) best = c;
            }
            return best;
        }

        /// <summary>
        ///     The seconds until the stream's beaten boss of this step is back: 0 when it is (its time is up, or a scroll
        ///     called it), -1 when the stream has not beaten it. The caller holds the lock.
        /// </summary>
        private int BossBackIn(StreamTower tower, int step, DateTime now)
        {
            if (step < 1 || step >= tower.Floor || Tower.Get(step) == null) return -1;
            if (HasStep(tower.BossCalled, step)) return 0;
            var fell = DateTime.MinValue;
            foreach (var c in gameData.GetTowerClears(tower.UserId))
                if (c.Floor == step && c.Cleared > fell) fell = c.Cleared;
            if (fell == DateTime.MinValue) return 0; // beaten before the clears were kept: back
            return TowerRepeat.SecondsLeft(step, fell, now);
        }

        private static bool HasStep(string steps, int step)
        {
            if (string.IsNullOrEmpty(steps)) return false;
            foreach (var part in steps.Split(','))
                if (int.TryParse(part, out var n) && n == step) return true;
            return false;
        }

        private static string WithStep(string steps, int step) =>
            HasStep(steps, step) ? steps : string.IsNullOrEmpty(steps) ? step.ToString() : steps + "," + step;

        private static string WithoutStep(string steps, int step)
        {
            if (!HasStep(steps, step)) return steps;
            var kept = steps.Split(',').Where(x => !(int.TryParse(x, out var n) && n == step)).ToArray();
            return kept.Length == 0 ? null : string.Join(",", kept);
        }

        /// <summary>
        ///     A Tower Boss Scroll read by a character of the session: one scroll goes (the backpack first, then the
        ///     stash) and every boss the stream has beaten that is still away is back at once (the owner, 2026-12-01:
        ///     easy to use, from anywhere, and all of them; before it was the boss of the part the reader stood on).
        ///     The game asks with step 0; the answer's Floor is then how many came back. A step above 0 still calls
        ///     that one boss back. Refused when nothing is away or the stream has beaten nothing, so a scroll is
        ///     never wasted.
        /// </summary>
        public TowerScrollResult UseScroll(SessionToken token, int step, Guid characterId)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return new TowerScrollResult { Result = 4, Floor = step };
            var character = gameData.GetActiveSessionCharacters(session).FirstOrDefault(c => c.Id == characterId);
            if (character == null) return new TowerScrollResult { Result = 4, Floor = step, State = State(session.UserId) };
            lock (mutex)
            {
                var tower = GetOrCreate(session.UserId);
                if (step <= 0)
                {
                    if (tower.Floor <= 1) return new TowerScrollResult { Result = 3, Floor = 0, State = State(session.UserId) };
                    var now = DateTime.UtcNow;
                    var away = new List<int>();
                    for (var s = 1; s < tower.Floor; s++)
                        if (BossBackIn(tower, s, now) > 0) away.Add(s);
                    if (away.Count == 0) return new TowerScrollResult { Result = 2, Floor = 0, State = State(session.UserId) };
                    if (!gameManager.TakeTowerBossScroll(character)) return new TowerScrollResult { Result = 1, Floor = 0, State = State(session.UserId) };
                    foreach (var s in away) tower.BossCalled = WithStep(tower.BossCalled, s);
                    tower.Updated = now;
                    gameData.Touch();
                    return new TowerScrollResult { Result = 0, Floor = away.Count, State = State(session.UserId) };
                }
                var left = BossBackIn(tower, step, DateTime.UtcNow);
                if (left < 0) return new TowerScrollResult { Result = 3, Floor = step, State = State(session.UserId) };
                if (left == 0) return new TowerScrollResult { Result = 2, Floor = step, State = State(session.UserId) };
                if (!gameManager.TakeTowerBossScroll(character)) return new TowerScrollResult { Result = 1, Floor = step, State = State(session.UserId) };
                tower.BossCalled = WithStep(tower.BossCalled, step);
                tower.Updated = DateTime.UtcNow;
                gameData.Touch();
            }
            return new TowerScrollResult { Result = 0, Floor = step, State = State(session.UserId) };
        }

        /// <summary>
        ///     The fastest kills of the bosses the stream has beaten (or of one step): the stream's own, with how often it
        ///     has beaten each, and the world's with the stream that holds it.
        /// </summary>
        public TowerRecord[] Records(SessionToken token, int step = 0)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return Array.Empty<TowerRecord>();
            var own = gameData.GetTowerClears(session.UserId);
            var all = gameData.GetTowerClears();
            var steps = own.Select(x => x.Floor).Where(x => step <= 0 || x == step).Distinct().OrderBy(x => x).ToList();
            if (step > 0 && steps.Count == 0) steps.Add(step);
            var list = new List<TowerRecord>();
            foreach (var s in steps)
            {
                var mine = Best(own, s);
                var world = Best(all, s);
                list.Add(new TowerRecord
                {
                    Floor = s,
                    StreamSeconds = mine?.Seconds ?? 0,
                    StreamPlayers = mine?.Players ?? 0,
                    StreamKills = own.Count(x => x.Floor == s),
                    WorldSeconds = world?.Seconds ?? 0,
                    WorldPlayers = world?.Players ?? 0,
                    WorldBy = world != null ? gameData.GetUser(world.UserId)?.UserName : null,
                });
            }
            return list.ToArray();
        }

        /// <summary>!auto tower for a character of the session: on or off, kept with the character for every stream.</summary>
        public bool SetAutoJoin(SessionToken token, Guid characterId, bool on)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return false;
            var character = gameData.GetActiveSessionCharacters(session).FirstOrDefault(c => c.Id == characterId);
            var state = character != null ? gameData.GetCharacterState(character.StateId) : null;
            if (state == null) return false;
            if ((state.AutoJoinTower ?? false) != on)
            {
                state.AutoJoinTower = on ? true : (bool?)null;
                gameData.Touch();
            }
            return true;
        }

        /// <summary>The session's characters that go into the tower by themselves (!auto tower).</summary>
        public Guid[] AutoJoiners(SessionToken token)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return Array.Empty<Guid>();
            return gameData.GetActiveSessionCharacters(session)
                .Where(c => gameData.GetCharacterState(c.StateId)?.AutoJoinTower == true)
                .Select(c => c.Id).ToArray();
        }

        /// <summary>
        ///     !tower skill for a character of the session: the combat skill (RavenNest.Models.Skill as a number) it trains
        ///     in the tower, or null to keep what it was training. Kept with the character for every stream.
        /// </summary>
        public bool SetCombatStyle(SessionToken token, Guid characterId, int? skill)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return false;
            var character = gameData.GetActiveSessionCharacters(session).FirstOrDefault(c => c.Id == characterId);
            var state = character != null ? gameData.GetCharacterState(character.StateId) : null;
            if (state == null) return false;
            if (skill.HasValue && skill.Value < 0) skill = null;
            if (state.TowerCombatStyle != skill)
            {
                state.TowerCombatStyle = skill;
                gameData.Touch();
            }
            return true;
        }

        /// <summary>The session's characters with a !tower skill, and the skill of each.</summary>
        public Dictionary<Guid, int> CombatStyles(SessionToken token)
        {
            var result = new Dictionary<Guid, int>();
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return result;
            foreach (var c in gameData.GetActiveSessionCharacters(session))
            {
                var style = gameData.GetCharacterState(c.StateId)?.TowerCombatStyle;
                if (style.HasValue) result[c.Id] = style.Value;
            }
            return result;
        }

        /// <summary>A stream's place on the leaderboard: the highest part it has cleared (as a step, and as its floor and part).</summary>
        public sealed class Leader
        {
            public Guid UserId;
            public string Name;
            /// <summary>The highest step cleared.</summary>
            public int Step;
            public int Floor;
            public int Part;
            /// <summary>Floors whose boss the stream has beaten.</summary>
            public int FloorsCleared;
            public DateTime Cleared;
        }

        // what a character wears, as the items it looks like: for its statue (no pets, no boats)
        private Guid[] WornLooks(Guid characterId)
        {
            var looks = new List<Guid>();
            foreach (var worn in gameData.GetEquippedItems(characterId))
            {
                var item = gameData.GetItem(worn.ItemId);
                if (item == null || item.Type == (int)RavenNest.Models.ItemType.Pet || item.Type == (int)RavenNest.Models.ItemType.Boat) continue;
                looks.Add(worn.TransmogrificationId ?? worn.ItemId);
            }
            return looks.ToArray();
        }

        /// <summary>How many climbers the game is given for the stone.</summary>
        public const int ClimbersShown = 5;

        // a clear counts once for each character that fought in it, on the stream it was fought on
        private void RecordClimbers(Guid userId, Guid[] characterIds, int step, Guid[] lastHits)
        {
            lock (mutex)
            {
                var known = gameData.GetTowerClimbers(userId);
                foreach (var id in characterIds)
                {
                    var climber = known.FirstOrDefault(x => x.CharacterId == id);
                    if (climber == null)
                    {
                        climber = new TowerClimber { Id = Guid.NewGuid(), UserId = userId, CharacterId = id };
                        gameData.Add(climber);
                    }
                    climber.Clears++;
                    if (step > climber.Highest) climber.Highest = step;
                    if (lastHits != null && lastHits.Contains(id)) climber.LastHits++;
                    climber.Updated = DateTime.UtcNow;
                }
            }
        }

        /// <summary>
        ///     The stream's best climbers, for the game (the stone and the statue at the tower's foot): the characters
        ///     that fought in most of this stream's clears; on a tie the one that was there for the higher part, then
        ///     the one with more last blows, then the one that got there first. Names and looks only, which the game
        ///     and the website show of any character.
        /// </summary>
        public TowerClimberInfo[] Climbers(SessionToken token, int count = ClimbersShown)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return Array.Empty<TowerClimberInfo>();
            var list = new List<TowerClimberInfo>();
            foreach (var x in gameData.GetTowerClimbers(session.UserId)
                .Where(x => x.Clears > 0)
                .OrderByDescending(x => x.Clears).ThenByDescending(x => x.Highest).ThenByDescending(x => x.LastHits).ThenBy(x => x.Updated))
            {
                var character = gameData.GetCharacter(x.CharacterId);
                if (character == null) continue;
                list.Add(new TowerClimberInfo
                {
                    CharacterId = character.Id,
                    Name = character.Name,
                    Clears = x.Clears,
                    Highest = x.Highest,
                    LastHits = x.LastHits,
                    Appearance = ModelMapper.MapAppearance(gameData, character),
                    Gear = WornLooks(character.Id),
                });
                if (list.Count >= count) break;
            }
            return list.ToArray();
        }

        /// <summary>
        ///     The highest part each stream has cleared, for the website: by floor, then by part, earlier first on a tie
        ///     (which is the order of the steps).
        /// </summary>
        public IReadOnlyList<Leader> Leaderboard(int count)
        {
            return HighestClears(gameData.GetTowerClears())
                .Take(count)
                .Select(x => new Leader
                {
                    UserId = x.UserId,
                    Name = gameData.GetUser(x.UserId)?.UserName ?? "?",
                    Step = x.Floor,
                    Floor = Tower.FloorOf(x.Floor),
                    Part = Tower.PartOf(x.Floor),
                    FloorsCleared = Tower.FloorsCleared(x.Floor),
                    Cleared = x.Cleared,
                })
                .ToList();
        }

        /// <summary>
        ///     Each stream's first clear of the highest part it has cleared, the highest first and the earliest first on a
        ///     tie. A boss beaten again is a clear of its own with a later date, so it must be the first one that counts.
        /// </summary>
        public static IEnumerable<TowerClear> HighestClears(IEnumerable<TowerClear> clears) =>
            clears
                .Where(x => Tower.Get(x.Floor) != null)
                .GroupBy(x => x.UserId)
                .Select(g => g.OrderByDescending(x => x.Floor).ThenBy(x => x.Cleared).First())
                .OrderByDescending(x => x.Floor).ThenBy(x => x.Cleared);

        /// <summary>
        ///     The highest step the website shows in full (no spoilers, Zerratar 2026-11-07): the highest part any stream
        ///     has reached, the one after the highest cleared anywhere.
        /// </summary>
        public int Revealed()
        {
            var clears = gameData.GetTowerClears();
            return Math.Min(Playable(), Tower.Revealed(clears.Count == 0 ? 0 : clears.Max(x => x.Floor)));
        }

        /// <summary>The first version with floors 8 and 9. The server often knows a floor before any player has it.</summary>
        public static readonly Version FloorsAfterSevenFrom = new Version(0, 9, 9);

        /// <summary>
        ///     From 0.9.9 the experience bonus is that of the highest floor the stream has reached, on every part (the
        ///     game's TowerManager.ExpBonus); before, each floor had its own. For what the website says.
        /// </summary>
        public static bool ExpOfHighestFloor(GameData gameData) => gameData?.Client != null && gameData.GetClientVersion() >= FloorsAfterSevenFrom;

        public bool ExpOfHighest => ExpOfHighestFloor(gameData);

        // the top part of the released game: the website tells of nothing above it
        private int Playable() => gameData.GetClientVersion() >= FloorsAfterSevenFrom ? Tower.TopFloor : Tower.LastStep(7);

        /// <summary>A part's first clear in the world.</summary>
        public sealed class FirstClear
        {
            public string Name;
            public DateTime Cleared;
            public int Players;
            public int Attempts;
            /// <summary>Who landed the last blow (a floor boss's clear), or null.</summary>
            public string LastHitBy;
        }

        /// <summary>
        ///     Each part's first clear in the world, by step: who, when, with how many. A floor boss's is the world first
        ///     that was announced; the others are the quieter record for the website.
        /// </summary>
        public IReadOnlyDictionary<int, FirstClear> FirstClears()
        {
            return gameData.GetTowerClears()
                .GroupBy(x => x.Floor)
                .ToDictionary(g => g.Key, g =>
                {
                    var first = g.OrderBy(x => x.Cleared).First();
                    return new FirstClear
                    {
                        Name = gameData.GetUser(first.UserId)?.UserName ?? "?",
                        Cleared = first.Cleared,
                        Players = first.Players,
                        Attempts = first.Attempts,
                        LastHitBy = first.LastHitCharacterId != null ? gameData.GetCharacter(first.LastHitCharacterId.Value)?.Name : null,
                    };
                });
        }

        /// <summary>The stream's step, or 0 when it has never been in the tower (for the website's town page).</summary>
        public int StepOf(Guid userId) => gameData.GetStreamTower(userId)?.Floor ?? 0;

        /// <summary>
        ///     A gate was cleared (the game's docs/tower-worlds-proposal.md section 16; dungeons from v0.9.8): the
        ///     dungeon's rewards at the rank's loot tier, a chance of the gate floor's class gear with its element's gem,
        ///     and more chest rolls: one for a red gate and what the goal earned (a beaten race clock, a vault's chests,
        ///     the escort brought out; at most RavenNest.Combat.Gates.MaxExtraRolls). The rank is held to what the stream's climb
        ///     allows (RavenNest.Combat.Gates.Cap), so a game cannot pay itself an S gate on floor 1. The dungeon's own
        ///     throttle (one reward in five seconds a session) holds for gates too.
        /// </summary>
        /// <param name="rank">The gate's rank (RavenNest.Combat.GateRank, E = 0 to S = 5).</param>
        /// <param name="step">The part whose guardian guarded it (its floor's gear and gem).</param>
        /// <param name="red">A red gate.</param>
        /// <param name="extra">The chest rolls the goal earned (0 to RavenNest.Combat.Gates.MaxExtraRolls).</param>
        /// <param name="isBreak">A won break: paid the same, but it counts as a won raid, not a cleared dungeon.</param>
        public EventItemReward[] GateCleared(SessionToken token, int rank, int step, bool red, int extra, Guid[] characters, bool isBreak = false)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null || characters == null || characters.Length == 0) return Array.Empty<EventItemReward>();
            var streamStep = StepOf(session.UserId);
            var cap = Gates.Cap(streamStep);
            var gateRank = (GateRank)Math.Max(0, Math.Min((int)GateRank.S, rank));
            if (gateRank > cap) gateRank = cap;
            // the guardian's part must be one the stream has reached
            var climb = Gates.ClimbStep(streamStep);
            if (step < 1 || step > climb) step = Math.Min(climb, Math.Max(1, step));

            var tier = Gates.LootTier(gateRank, red);
            // a game retries a reward it did not hear back about: one gate in five seconds a session
            var now = DateTime.UtcNow;
            if (lastGate.TryGetValue(session.Id, out var last) && now - last <= TimeSpan.FromSeconds(5)) return Array.Empty<EventItemReward>();
            lastGate[session.Id] = now;

            var rewards = new List<EventItemReward>();
            var paid = gameManager.GetDungeonRewardsAsync(token, tier, characters, isBreak);
            if (paid == null) return null;
            rewards.AddRange(paid);
            rewards.AddRange(gameManager.RollTowerGear(session, step, characters, false));
            var rolls = Math.Max(0, Math.Min(Gates.MaxExtraRolls, extra)) + (red ? 1 : 0);
            if (rolls > 0) rewards.AddRange(gameManager.RollTowerChest(session, tier, characters, rolls));

            // the sigils the gate brought back count on the climb's part when it asks for them (step 4)
            lock (mutex)
            {
                var tower = GetOrCreate(session.UserId);
                var definition = Tower.Get(tower.Floor);
                if (Tower.GateItemOf(definition) != null)
                {
                    var progress = Tower.ParseProgress(definition, tower.Progress);
                    var fractions = Tower.ParseFractions(tower.Progress);
                    if (Tower.AddGateItems(definition, progress, Tower.GateSigils(characters.Distinct().Count(), red)) > 0)
                    {
                        tower.Progress = Tower.FormatProgress(progress, fractions);
                        tower.Updated = DateTime.UtcNow;
                        gameData.Touch();
                    }
                }
            }
            return rewards.ToArray();
        }

        private readonly ConcurrentDictionary<Guid, DateTime> lastGate = new ConcurrentDictionary<Guid, DateTime>();

        /// <summary>Gates came with v0.9.8: a session of an older game has none.</summary>
        private static readonly Version GatesFrom = new Version(0, 9, 8);

        private static bool HasGates(SessionToken token) =>
            token != null && GameVersion.TryParse(token.ClientVersion, out var version) && version >= GatesFrom;

        public TowerState State(Guid userId)
        {
            var tower = gameData.GetStreamTower(userId);
            var floor = tower?.Floor ?? 1;
            var definition = Tower.Get(floor);
            Dictionary<string, int> progress;
            lock (mutex) progress = tower != null ? Progress(tower, definition) : Tower.ParseProgress(definition, null);
            var first = gameData.GetTowerClears().Where(x => x.Floor == floor).OrderBy(x => x.Cleared).FirstOrDefault();
            return new TowerState
            {
                Floor = floor,
                TopFloor = Tower.TopFloor,
                Objectives = definition?.Objectives.Where(q => q.Counted)
                    .Select(q => new TowerObjectiveProgress { Id = q.Id, Kind = (int)q.Kind, Count = progress[q.Id], Amount = q.Amount }).ToArray() ?? Array.Empty<TowerObjectiveProgress>(),
                BossOpen = definition != null && Tower.ObjectivesDone(definition, progress),
                Attempts = tower?.Attempts ?? 0,
                // parts, not kills: a boss fought again is one more clear of the same part
                Cleared = gameData.GetTowerClears(userId).Select(x => x.Floor).Distinct().Count(),
                BossBackIn = BackIn(tower),
                FirstClearBy = first != null ? gameData.GetUser(first.UserId)?.UserName : null,
            };
        }

        // the seconds until each boss the stream has beaten is back, by step
        private int[] BackIn(StreamTower tower)
        {
            if (tower == null || tower.Floor <= 1) return Array.Empty<int>();
            var count = Math.Min(tower.Floor - 1, Tower.TopFloor);
            var now = DateTime.UtcNow;
            var fell = new DateTime[count];
            foreach (var c in gameData.GetTowerClears(tower.UserId))
                if (c.Floor >= 1 && c.Floor <= count && c.Cleared > fell[c.Floor - 1]) fell[c.Floor - 1] = c.Cleared;
            var back = new int[count];
            for (var i = 0; i < count; ++i)
                back[i] = HasStep(tower.BossCalled, i + 1) || fell[i] == default ? 0 : TowerRepeat.SecondsLeft(i + 1, fell[i], now);
            return back;
        }

        // the part's progress with the gathering kept in memory counted in (and written when it changed anything);
        // the caller holds the lock
        private Dictionary<string, int> Progress(StreamTower tower, TowerFloorDefinition definition)
        {
            var progress = Tower.ParseProgress(definition, tower.Progress);
            var fractions = Tower.ParseFractions(tower.Progress);
            if (definition != null && TakeGathered(tower, definition, progress, fractions))
            {
                tower.Progress = Tower.FormatProgress(progress, fractions);
                tower.Updated = DateTime.UtcNow;
                gameData.Touch();
            }
            return progress;
        }

        private StreamTower GetOrCreate(Guid userId)
        {
            var tower = gameData.GetStreamTower(userId);
            if (tower != null) return tower;
            tower = new StreamTower { Id = Guid.NewGuid(), UserId = userId, Floor = 1, Created = DateTime.UtcNow };
            gameData.Add(tower);
            return tower;
        }
    }
}
