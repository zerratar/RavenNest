using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.DataModels;
using RavenNest.Models;
using Skill = RavenNest.Models.Skill;
using Skills = RavenNest.DataModels.Skills;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// Where the server's activity reaches the quests: gathering, experience, crafting, raids, dungeons and kills
    /// call these as they happen, on whatever thread they run. <see cref="QuestManager"/>, the stream quests and the
    /// achievements listen.
    /// </summary>
    /// <remarks>
    /// Static so the task processors (made with <c>new T()</c>, without services) can report too, as
    /// <c>GameEventRouter.Handler</c> does for events.
    /// </remarks>
    public static class QuestTracker
    {
        internal static QuestManager Listener;
        internal static StreamQuestManager StreamListener;
        internal static ClanQuestManager ClanListener;
        internal static AchievementManager Achievements;

        /// <summary>The hidden achievement for the Ravebridge quest that takes Commaster's and RavenMMO's cowbells.</summary>
        public const string NotTheBellAchievement = "notthebell";
        internal static StreamerQuestManager StreamerListener;
        internal static VillageStoryManager Stories;
        internal static TowerManager Tower;

        private static void Report(Character character, string objective, int skill, long amount)
        {
            Listener?.Progress(character, objective, skill, amount);
            StreamListener?.Progress(character, objective, skill, amount);
            StreamerListener?.Progress(character, objective, skill, amount);
            Stories?.Activity(character, objective, skill, amount);
            ClanListener?.Progress(character, objective, amount);
            Achievements?.Activity(character, objective, skill, amount);
        }

        /// <summary>
        ///     One gathering round (a resource for the village) of a skill. The tower counts it too, for the gather
        ///     objectives of the part the character's stream is on.
        /// </summary>
        public static void Gathered(Character character, Skill skill)
        {
            Report(character, QuestManager.Gather, (int)skill, 1);
            Tower?.Gathered(character, skill);
        }

        public static void Experience(Character character, int skillIndex, double gained)
        {
            if (gained > 0) Listener?.Progress(character, QuestManager.Exp, skillIndex, (long)Math.Floor(gained));
        }

        /// <summary>Levels gained in any skill (stream quests count them, the all-rounder looks at the lowest).</summary>
        public static void LevelsGained(Character character, int skillIndex, int levels)
        {
            if (levels <= 0) return;
            StreamListener?.Progress(character, StreamQuestManager.Levels, -1, levels);
            StreamerListener?.Progress(character, StreamQuestManager.Levels, -1, levels);
            Achievements?.LevelsChanged(character);
        }

        /// <summary>Items made: crafted (Crafting), cooked (Cooking) or brewed (Alchemy).</summary>
        public static void Made(Character character, Skill skill, long amount)
        {
            var objective = skill == Skill.Cooking ? QuestManager.Cook : skill == Skill.Alchemy ? QuestManager.Brew : QuestManager.Craft;
            if (amount > 0) Report(character, objective, -1, amount);
        }

        public static void RaidWon(IReadOnlyList<Character> characters) => ReportGroup(characters, QuestManager.Raid);
        public static void DungeonCleared(IReadOnlyList<Character> characters) => ReportGroup(characters, QuestManager.Dungeon);

        /// <summary>
        /// A raid won or a dungeon cleared together: one each for the characters' own quests and achievements, but one for
        /// the whole group in the stream's shared goals (stream quest, streamer goal, village story), where everyone in it
        /// is credited. Reported per character, the first two of fifteen filled a "2 dungeons" stream quest on their own
        /// and were its only helpers.
        /// </summary>
        private static void ReportGroup(IReadOnlyList<Character> characters, string objective)
        {
            if (characters == null || characters.Count == 0) return;
            foreach (var character in characters)
            {
                Listener?.Progress(character, objective, -1, 1);
                Achievements?.Activity(character, objective, -1, 1);
                ClanListener?.Progress(character, objective, 1);
            }

            // a raid war brings another stream's players: each stream counts its own
            foreach (var group in characters.Where(c => c?.UserIdLock != null).GroupBy(c => c.UserIdLock.Value))
            {
                var stream = group.ToList();
                StreamListener?.GroupProgress(stream, objective);
                StreamerListener?.GroupProgress(stream, objective);
                Stories?.GroupActivity(stream, objective);
            }
        }

        /// <summary>A hero mode wave run held this many waves (the streamer's character in the session reports it).</summary>
        public static void HeroWaves(Character character, int waves)
        {
            if (waves > 0) Report(character, QuestManager.HeroWave, -1, waves);
        }

        /// <summary>Kills of one kind of monster in the tower (the game reports them per character).</summary>
        public static void TowerKills(Character character, string kind, long count)
        {
            if (count > 0) Listener?.Progress(character, QuestManager.TowerKill, -1, count, kind);
        }

        /// <summary>
        ///     A character took part in a won tower boss attempt (a mini boss's or a floor boss's): its quests count it,
        ///     and the climber keeps the highest part, as its step (the part's number through every floor).
        /// </summary>
        public static void TowerCleared(Character character, int floor)
        {
            Listener?.Progress(character, QuestManager.TowerClear, -1, 1);
            ClanListener?.Progress(character, QuestManager.TowerClear, 1);
            Achievements?.Set(character, "climber", floor);
        }

        /// <summary>
        ///     A stream beat a tower boss (those of it who fought): the stream's quest counts the fight once, as it
        ///     counts a raid or a dungeon. The characters' own quests count it by <see cref="TowerCleared"/>.
        /// </summary>
        public static void TowerBossBeaten(IReadOnlyList<Character> characters)
        {
            if (characters == null || characters.Count == 0) return;
            foreach (var group in characters.Where(c => c?.UserIdLock != null).GroupBy(c => c.UserIdLock.Value))
                StreamListener?.GroupProgress(group.ToList(), QuestManager.TowerClear);
        }

        /// <summary>A character landed the last blow on a floor boss (TowerManager decides who): the title "the Finisher" and on.</summary>
        public static void TowerLastHit(Character character) => Achievements?.Add(character, TowerManager.LastHitAchievement, 1);

        /// <summary>A character was knocked out during a boss attempt on this part (its step).</summary>
        public static void TowerFell(Character character, int floor)
        {
            if (floor == 1) Achievements?.Add(character, "nibbled", 1); // by a bunny: Nibbles guards floor 1, part 1
        }

        public static void Kills(Character character, long count)
        {
            if (count > 0) Report(character, QuestManager.Kill, -1, count);
        }

        /// <summary>A creature tamed (!tame): a battle pet in the stable. The character's own quests count it.</summary>
        public static void Tamed(Character character) => Listener?.Progress(character, QuestManager.Tame, -1, 1);

        /// <summary>
        /// An item gathering dropped for a character: true when the stream's story wants it delivered and took it
        /// (it goes to the village instead of the inventory).
        /// </summary>
        public static bool ItemFound(Character character, Guid itemId) => Stories?.ItemFound(character, itemId) ?? false;

        /// <summary>A viewer gave the streamer's village a decor piece (!decor gift).</summary>
        public static void DecorGifted(Character character) => Achievements?.Add(character, "generous", 1);

        /// <summary>A helper of a stream quest that was done.</summary>
        public static void StreamQuestHelped(Character character) => Achievements?.Add(character, "helper", 1);
    }

    /// <summary>
    /// Personal quests (phases 1 and 3 of docs/quests-design.md in the game repository): each day three offers made
    /// for the character's levels and one weekly quest; up to three daily quests taken at a time; while a seasonal
    /// event runs, a seasonal quest a day as well; and the quest chains (QuestChains), one under way at a time.
    /// Progress is counted on the server from what the character does (<see cref="QuestTracker"/>); a chain's own steps
    /// are a delivery, a visit or an answer. A finished quest pays coins at once and tells the game (QuestCompleted),
    /// which adds the experience. A daily streak grows the daily rewards.
    /// </summary>
    /// <remarks>
    /// The catalog is here, as the decor price list is: templates that make a quest for a character, with numbers
    /// that fit them. An offer is made once per day (or week) and kept, so asking twice shows the same three.
    /// </remarks>
    public class QuestManager
    {
        public const string Gather = "gather";
        public const string Exp = "exp";
        public const string Craft = "craft";
        public const string Cook = "cook";
        public const string Brew = "brew";
        public const string Kill = "kill";
        public const string Raid = "raid";
        public const string Dungeon = "dungeon";
        /// <summary>Waves held in hero mode's wave runs (the game's WaveRun, reported with the run).</summary>
        public const string HeroWave = "hero_wave";
        public const string Deliver = "deliver";
        public const string Visit = "visit";
        public const string Answer = "answer";
        /// <summary>The tower: kills on its floors (of one kind of monster when the quest names one), floors cleared.</summary>
        public const string TowerKill = "tower_kill";
        public const string TowerClear = "tower_clear";
        /// <summary>Talking to someone in a tower town (!tower talk elm), named by the step.</summary>
        public const string Talk = "talk";
        /// <summary>Creatures tamed into battle pets (!tame), reported by BattlePetManager.</summary>
        public const string Tame = "tame";

        /// <summary>Ravebridge: a row kept for each Ravebridge quest paid (ClaimRavebridge), never shown as a quest.</summary>
        public const int Daily = 0, Weekly = 1, Seasonal = 2, Chain = 3, Ravebridge = 4;
        /// <summary>Locked: a chain (never a row) whose first chain is not finished yet (QuestChains.Chain.Requires).</summary>
        public const int Offered = 0, Active = 1, Done = 2, Expired = 3, Abandoned = 4, NotNow = 5, Locked = 6;
        public const int MaxActiveDaily = 3;
        public const int DailyOffers = 3;
        private const double StreakBonusPerDay = 0.1;
        private const int StreakBonusDays = 5;

        // The experience a quest pays, as a share of the reward skill's next level. A weekly quest pays six dailies, a
        // seasonal one one and a half; a grand chain twice a chain. ExperienceBooks' sizes are set to these (small a
        // daily, medium a chain, large a weekly).
        private const double DailyShare = 0.15;
        private const double ChainShare = 0.5;
        private const double WeeklyFactor = 6.0;
        private const double SeasonalFactor = 1.5;
        private const double GrandFactor = 2.0;

        /// <summary>Chains do not run out: far in the future, and still a date SQL Server takes.</summary>
        private static readonly DateTime Never = new DateTime(9999, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly Skill[] GatherSkills = { Skill.Woodcutting, Skill.Mining, Skill.Fishing, Skill.Farming, Skill.Gathering };

        /// <summary>A kind of quest: whether it suits a character, and the quest it makes for them.</summary>
        private sealed class Template
        {
            public string Key;
            public int Kind;
            public string Objective;

            /// <summary>For a seasonal quest, the event it belongs to.</summary>
            public string Event;

            /// <summary>A tower quest: only for a character who has been there when a guardian of the tower fell (the climber achievement).</summary>
            public bool Tower;
            public Func<Skills, Random, bool> Fits = (s, r) => true;
            public Func<Skills, Random, (int skill, long amount, int rewardSkill)> Make;
        }

        // First numbers, set 2026-10-25, to be balanced. A gathering round comes every 10 seconds, so 120 rounds is
        // about 20 minutes of training.
        private static readonly Template[] Catalog =
        {
            Gathering("gather", Daily, 90, 150),
            new Template { Key = "exp", Kind = Daily, Objective = Exp, Fits = (s, r) => Trainable(s).Any(), Make = (s, r) => ExpQuest(s, r, ExpMinutes["exp"]) },
            new Template { Key = "craft", Kind = Daily, Objective = Craft, Fits = (s, r) => s.CraftingLevel >= 10, Make = (s, r) => ((int)Skill.Crafting, r.Next(3, 9), (int)Skill.Crafting) },
            new Template { Key = "cook", Kind = Daily, Objective = Cook, Make = (s, r) => ((int)Skill.Cooking, r.Next(10, 31), (int)Skill.Cooking) },
            new Template { Key = "brew", Kind = Daily, Objective = Brew, Fits = (s, r) => s.AlchemyLevel >= 10, Make = (s, r) => ((int)Skill.Alchemy, r.Next(5, 16), (int)Skill.Alchemy) },
            new Template { Key = "kill", Kind = Daily, Objective = Kill, Make = (s, r) => (-1, r.Next(4, 13) * 10, (int)Skill.Slayer) },
            new Template { Key = "raid", Kind = Daily, Objective = Raid, Make = (s, r) => (-1, 1, (int)Skill.Slayer) },
            new Template { Key = "dungeon", Kind = Daily, Objective = Dungeon, Make = (s, r) => (-1, 1, (int)Skill.Slayer) },
            // more dailies (v0.9.7, 2026-11-20), all from objectives counted already: a weak skill to catch up, the
            // tower for those who climb it, and Taming for those who have begun it
            new Template { Key = "exp_weak", Kind = Daily, Objective = Exp, Fits = (s, r) => Trainable(s).Any(), Make = (s, r) => WeakQuest(s, r, ExpMinutes["exp_weak"]) },
            new Template { Key = "exp_taming", Kind = Daily, Objective = Exp, Fits = (s, r) => s.TamingLevel > 1 && s.TamingLevel < GameMath.MaxLevel, Make = (s, r) => SkillQuest(s, Skill.Taming, ExpMinutes["exp_taming"]) },
            new Template { Key = "tower_kill", Kind = Daily, Objective = TowerKill, Tower = true, Make = (s, r) => (-1, r.Next(3, 7) * 10, (int)Skill.Slayer) },
            new Template { Key = "tower_clear", Kind = Daily, Objective = TowerClear, Tower = true, Make = (s, r) => (-1, 1, (int)Skill.Slayer) },

            Gathering("weekly_gather", Weekly, 1200, 1800),
            new Template { Key = "weekly_exp", Kind = Weekly, Objective = Exp, Fits = (s, r) => Trainable(s).Any(), Make = (s, r) => ExpQuest(s, r, ExpMinutes["weekly_exp"]) },
            new Template { Key = "weekly_exp_weak", Kind = Weekly, Objective = Exp, Fits = (s, r) => Trainable(s).Any(), Make = (s, r) => WeakQuest(s, r, ExpMinutes["weekly_exp_weak"]) },
            new Template { Key = "weekly_craft", Kind = Weekly, Objective = Craft, Fits = (s, r) => s.CraftingLevel >= 10, Make = (s, r) => ((int)Skill.Crafting, r.Next(5, 9) * 5, (int)Skill.Crafting) },
            new Template { Key = "weekly_cook", Kind = Weekly, Objective = Cook, Make = (s, r) => ((int)Skill.Cooking, r.Next(10, 19) * 10, (int)Skill.Cooking) },
            new Template { Key = "weekly_brew", Kind = Weekly, Objective = Brew, Fits = (s, r) => s.AlchemyLevel >= 10, Make = (s, r) => ((int)Skill.Alchemy, r.Next(8, 17) * 5, (int)Skill.Alchemy) },
            new Template { Key = "weekly_tower_kill", Kind = Weekly, Objective = TowerKill, Tower = true, Make = (s, r) => (-1, r.Next(3, 6) * 100, (int)Skill.Slayer) },
            new Template { Key = "weekly_tower_clear", Kind = Weekly, Objective = TowerClear, Tower = true, Make = (s, r) => (-1, 3, (int)Skill.Slayer) },
            new Template { Key = "weekly_kill", Kind = Weekly, Objective = Kill, Make = (s, r) => (-1, r.Next(8, 13) * 100, (int)Skill.Slayer) },
            new Template { Key = "weekly_raid", Kind = Weekly, Objective = Raid, Make = (s, r) => (-1, 5, (int)Skill.Slayer) },
            new Template { Key = "weekly_dungeon", Kind = Weekly, Objective = Dungeon, Make = (s, r) => (-1, 3, (int)Skill.Slayer) },

            // phase 3: seasonal quests, one a day while the event runs, outside the three daily slots
            new Template { Key = "halloween_kill", Kind = Seasonal, Event = "halloween", Objective = Kill, Make = (s, r) => (-1, r.Next(66, 134), (int)Skill.Slayer) },
            new Template { Key = "halloween_harvest", Kind = Seasonal, Event = "halloween", Objective = Gather, Make = (s, r) => ((int)Skill.Farming, r.Next(6, 13) * 10, (int)Skill.Farming) },
            new Template { Key = "christmas_wood", Kind = Seasonal, Event = "christmas", Objective = Gather, Make = (s, r) => ((int)Skill.Woodcutting, r.Next(9, 16) * 10, (int)Skill.Woodcutting) },
            new Template { Key = "christmas_cook", Kind = Seasonal, Event = "christmas", Objective = Cook, Make = (s, r) => ((int)Skill.Cooking, r.Next(15, 41), (int)Skill.Cooking) },
        };

        private static Template Gathering(string key, int kind, int min, int max) => new Template
        {
            Key = key, Kind = kind, Objective = Gather,
            Make = (s, r) => { var skill = (int)GatherSkills[r.Next(GatherSkills.Length)]; return (skill, r.Next(min, max + 1) / 10 * 10, skill); }
        };

        /// <summary>
        /// The minutes of training an experience quest asks for (2026-12-14). Until then it asked for a share of the
        /// skill's next level, which is fine low down, but a level takes longer the higher it is (GameMath.Exp's
        /// minutes for a level): a quarter of level 901 was more than a day of training.
        /// </summary>
        private static readonly Dictionary<string, double> ExpMinutes = new Dictionary<string, double>
        {
            ["exp"] = 30, ["exp_weak"] = 30, ["exp_taming"] = 30,
            ["weekly_exp"] = 180, ["weekly_exp_weak"] = 180,
        };

        /// <summary>Experience in one of the character's best five skills: what the minutes of training give at their level.</summary>
        /// <remarks>
        /// Of the skills that can still gain any: a skill at the highest level gains none, so "gain Attack exp" could not
        /// be finished by a character with Attack at 999 (asked of everyone with maxed skills until 2026-11-20).
        /// </remarks>
        private static (int skill, long amount, int rewardSkill) ExpQuest(Skills s, Random r, double minutes)
        {
            var best = Trainable(s).OrderByDescending(x => x.Level).Take(5).ToList();
            return SkillQuest(s, (Skill)best[r.Next(best.Count)].Index, minutes);
        }

        /// <summary>Experience in one of the character's five lowest skills, to catch up.</summary>
        private static (int skill, long amount, int rewardSkill) WeakQuest(Skills s, Random r, double minutes)
        {
            var weakest = Trainable(s).OrderBy(x => x.Level).Take(5).ToList();
            return SkillQuest(s, (Skill)weakest[r.Next(weakest.Count)].Index, minutes);
        }

        private static (int skill, long amount, int rewardSkill) SkillQuest(Skills s, Skill skill, double minutes) =>
            ((int)skill, ExpAmount(s, skill, minutes), (int)skill);

        /// <summary>
        /// The experience the minutes of training give the skill at its level, without boosts: the game pays a level's
        /// experience over GameMath.Exp's minutes for that level (the server sends it these numbers, SessionSettings),
        /// whatever the skill. Health only gets a third of what combat gives, and Taming a quarter of what a pet out
        /// earns, so they ask for that share. At least 100.
        /// </summary>
        private static long ExpAmount(Skills s, Skill skill, double minutes)
        {
            var next = Math.Min((s.GetSkill((int)skill)?.Level ?? 1) + 1, GameMath.MaxLevel);
            var perMinute = GameMath.ExperienceForLevel(next) / Math.Max(1, GameMath.Exp.GetMaxMinutesForLevel(next));
            var share = skill == Skill.Health ? 1d / 3d : skill == Skill.Taming ? 0.25 : 1d;
            return Math.Max(100, (long)Math.Round(perMinute * minutes * share / 100) * 100);
        }

        /// <summary>
        /// The skills an experience quest can ask for: not Sailing (only gained aboard), not Slayer (only from raids and
        /// dungeons, a few ticks each, so a share of a level took days; the kill, raid and dungeon quests pay Slayer
        /// instead, 2026-12-14), and none at the highest level.
        /// </summary>
        private static IEnumerable<StatsUpdater> Trainable(Skills s) =>
            s.GetSkills().Where(x => x.Index != (int)Skill.Sailing && x.Index != (int)Skill.Slayer && x.Level < GameMath.MaxLevel);

        private readonly GameData gameData;
        private readonly PlayerInventoryProvider inventoryProvider;
        private readonly VillageDecorManager decorManager;
        private readonly ILogger<QuestManager> logger;
        private readonly object mutex = new object();

        public QuestManager(GameData gameData, PlayerInventoryProvider inventoryProvider, VillageDecorManager decorManager, ILogger<QuestManager> logger)
        {
            this.gameData = gameData;
            this.inventoryProvider = inventoryProvider;
            this.decorManager = decorManager;
            this.logger = logger;
            QuestTracker.Listener = this;
        }

        // ---- What the game asks ----------------------------------------------------------------------

        /// <summary>
        /// The character's quests now: making today's offers and this week's quest the first time. A visit step is
        /// finished here when the character is on the island it names (asking is how a player "talks" there).
        /// </summary>
        public QuestList GetQuests(SessionToken token, Guid characterId)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return null;
            lock (mutex)
            {
                var quests = Refresh(character);
                var chain = quests.FirstOrDefault(q => q.Kind == Chain && q.State == Active);
                if (chain != null && chain.Objective == Visit)
                {
                    var island = gameData.GetCharacterState(character.StateId)?.Island;
                    if (!string.IsNullOrEmpty(island) && string.Equals(island, chain.Target, StringComparison.OrdinalIgnoreCase))
                    {
                        chain.Progress = chain.Amount;
                        StepDone(character, chain);
                        quests = gameData.GetCharacterQuests(character.Id);
                    }
                }

                return ListOf(character, quests, token);
            }
        }

        /// <summary>
        /// The website's quest page: a character's quests now, as the game would see them (today's offers and this
        /// week's quest are made the first time), without finishing a visit step: only asking from the game does that.
        /// </summary>
        public QuestList Peek(Guid characterId)
        {
            var character = gameData.GetCharacter(characterId);
            if (character == null) return null;
            lock (mutex)
            {
                return ListOf(character, Refresh(character));
            }
        }

        /// <param name="token">The game asking, which is told only of the chains it has texts for; null (the website) for all.</param>
        private QuestList ListOf(Character character, IReadOnlyList<CharacterQuest> quests, SessionToken token = null)
        {
            {
                var stats = gameData.GetCharacterQuestStats(character.Id);
                var now = DateTime.UtcNow;
                var day = DayOf(now);
                return new QuestList
                {
                    Active = quests.Where(q => q.Kind == Daily && q.State == Active).OrderBy(q => q.Accepted).Select(Info).ToArray(),
                    Offers = quests.Where(q => q.Kind == Daily && q.State == Offered && q.Period == day).OrderBy(q => q.Slot).Select(Info).ToArray(),
                    Weekly = quests.Where(q => q.Kind == Weekly && q.Period == WeekOf(now)).Select(Info).FirstOrDefault(),
                    Seasonal = quests.Where(q => q.Kind == Seasonal && q.Period == day).Select(Info).FirstOrDefault(),
                    Chain = quests.Where(q => q.Kind == Chain && q.State == Active).Select(Info).FirstOrDefault(),
                    Chains = Chains(quests, token),
                    Streak = CurrentStreak(stats),
                    DailiesCompleted = stats?.DailiesCompleted ?? 0,
                };
            }
        }

        /// <summary>Takes one of today's offers (slot 0 to 2), the weekly quest (slot -1) or today's seasonal quest (-2).</summary>
        public QuestActionResult Accept(SessionToken token, Guid characterId, int slot)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new QuestActionResult { Error = "notinsession" };
            lock (mutex)
            {
                var quests = Refresh(character);
                var now = DateTime.UtcNow;
                var quest = slot == -1 ? quests.FirstOrDefault(q => q.Kind == Weekly && q.Period == WeekOf(now))
                    : slot == -2 ? quests.FirstOrDefault(q => q.Kind == Seasonal && q.Period == DayOf(now))
                    : quests.FirstOrDefault(q => q.Kind == Daily && q.Period == DayOf(now) && q.Slot == slot);
                if (quest == null) return new QuestActionResult { Error = slot == -2 ? "notnow" : "unknown" };
                if (quest.State == Active) return new QuestActionResult { Error = "taken", Quest = Info(quest) };
                if (quest.State == Done) return new QuestActionResult { Error = "done", Quest = Info(quest) };
                if (quest.State != Offered) return new QuestActionResult { Error = "expired", Quest = Info(quest) };
                if (quest.Kind == Daily && quests.Count(q => q.Kind == Daily && q.State == Active) >= MaxActiveDaily)
                    return new QuestActionResult { Error = "full", Quest = Info(quest) };

                quest.State = Active;
                quest.Accepted = now;
                return new QuestActionResult { Ok = true, Quest = Info(quest) };
            }
        }

        /// <summary>Begins a quest chain from its first step: one under way at a time, each finished once.</summary>
        public QuestActionResult BeginChain(SessionToken token, Guid characterId, string key)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new QuestActionResult { Error = "notinsession" };
            var definition = QuestChains.Get(key);
            if (definition == null || !ClientKnows(token, definition)) return new QuestActionResult { Error = "unknown" };
            lock (mutex)
            {
                var quests = Refresh(character);
                var current = quests.FirstOrDefault(q => q.Kind == Chain && q.State == Active);
                if (current != null) return new QuestActionResult { Error = current.Key == key ? "taken" : "busy", Quest = Info(current) };
                if (quests.Any(q => q.Kind == Chain && q.Key == key && q.State == Done)) return new QuestActionResult { Error = "done" };
                // a chain a wrong answer ended stays away for a while (QuestChains.Step.Fails)
                if (quests.Any(q => q.Kind == Chain && q.Key == key && q.State == Abandoned && q.Expires > DateTime.UtcNow)) return new QuestActionResult { Error = "notyet" };
                if (definition.Event != null && !VillageDecorManager.IsRunning(definition.Event, DateTime.UtcNow)) return new QuestActionResult { Error = "notnow" };
                // a sequel: the game says which chain comes first, from the key
                if (IsLocked(definition, quests)) return new QuestActionResult { Error = "locked", Quest = new QuestInfo { Key = definition.Requires, Kind = Chain } };

                var skills = gameData.GetCharacterSkills(character.SkillsId);
                if (skills == null) return new QuestActionResult { Error = "unknown" };
                var average = skills.GetSkills().Average(x => x.Level);
                var rewardLevel = skills.GetSkill((int)definition.RewardSkill)?.Level ?? 1;
                var grand = definition.Grand ? GrandFactor : 1.0;
                var now = DateTime.UtcNow;
                var quest = new CharacterQuest
                {
                    Id = Guid.NewGuid(),
                    CharacterId = character.Id,
                    Key = key,
                    Kind = Chain,
                    Period = "chain",
                    State = Active,
                    // a chain pays about ten dailies, and half a level of its skill; a grand one twice that
                    RewardCoins = (long)Math.Round((300 + average * 15) * 10 * grand / 10) * 10,
                    RewardExp = Math.Round(GameMath.ExperienceForLevel(Math.Min(rewardLevel + 1, GameMath.MaxLevel)) * ChainShare * grand),
                    RewardSkill = (int)definition.RewardSkill,
                    Offered = now,
                    Accepted = now,
                    Expires = Never,
                };
                SetStep(quest, definition, 0, skills);
                gameData.Add(quest);
                return new QuestActionResult { Ok = true, Quest = Info(quest) };
            }
        }

        /// <summary>
        /// Hands in what the chain's delivery step asks for from the character's inventory: as much as the step still
        /// needs and the character has; the rest can follow later.
        /// </summary>
        public QuestActionResult DeliverItems(SessionToken token, Guid characterId)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new QuestActionResult { Error = "notinsession" };
            lock (mutex)
            {
                var quest = Refresh(character).FirstOrDefault(q => q.Kind == Chain && q.State == Active);
                if (quest == null) return new QuestActionResult { Error = "unknown" };
                if (quest.Objective != Deliver) return new QuestActionResult { Error = "notstep", Quest = Info(quest) };

                var item = gameData.GetItems().FirstOrDefault(i => string.Equals(i.Name, quest.Target, StringComparison.OrdinalIgnoreCase));
                if (item == null) return new QuestActionResult { Error = "unknown", Quest = Info(quest) };

                var inventory = inventoryProvider.Get(character.Id);
                var needed = quest.Amount - quest.Progress;
                long delivered = 0;
                foreach (var stack in inventory.GetUnequippedItems().Where(x => x.ItemId == item.Id && !x.Soulbound).ToList())
                {
                    if (delivered >= needed) break;
                    var take = Math.Min(stack.Amount, needed - delivered);
                    if (take > 0 && inventory.RemoveItem(stack, take)) delivered += take;
                }

                if (delivered == 0) return new QuestActionResult { Error = "nothing", Quest = Info(quest) };
                quest.Progress += delivered;
                var info = Info(quest);
                if (quest.Progress >= quest.Amount) StepDone(character, quest);
                gameData.Touch();
                return new QuestActionResult { Ok = true, Quest = info, Delivered = delivered };
            }
        }

        /// <summary>Answers the chain's riddle or choice (from 1). A wrong answer can be tried again.</summary>
        public QuestActionResult AnswerStep(SessionToken token, Guid characterId, int answer)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new QuestActionResult { Error = "notinsession" };
            lock (mutex)
            {
                var quest = Refresh(character).FirstOrDefault(q => q.Kind == Chain && q.State == Active);
                if (quest == null) return new QuestActionResult { Error = "unknown" };
                if (quest.Objective != Answer) return new QuestActionResult { Error = "notstep", Quest = Info(quest) };
                var step = QuestChains.Get(quest.Key)?.Steps[quest.Step];
                if (step == null || answer < 1 || answer > step.Options) return new QuestActionResult { Error = "unknown", Quest = Info(quest) };

                var info = Info(quest);
                if (step.Correct != 0 && step.Correct != answer)
                {
                    QuestTracker.Achievements?.Add(character, "wrong", 1);
                    if (step.Fails)
                    {
                        // the chain is over: it can be begun again when the time is up (BeginChain reads Expires)
                        quest.State = Abandoned;
                        quest.Expires = DateTime.UtcNow.AddHours(QuestChains.FailHours);
                        gameData.Touch();
                        return new QuestActionResult { Error = "failed", Quest = info };
                    }
                    return new QuestActionResult { Error = "wrong", Quest = info };
                }

                quest.Progress = quest.Amount;
                info.Progress = quest.Amount;
                StepDone(character, quest);
                return new QuestActionResult { Ok = true, Quest = info };
            }
        }

        /// <summary>
        ///     Talks to someone in a tower town (!tower talk elm): finishes the chain's talk step when it names them. The
        ///     game asks only for players who are in the town.
        /// </summary>
        public QuestActionResult TalkStep(SessionToken token, Guid characterId, string npc)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new QuestActionResult { Error = "notinsession" };
            lock (mutex)
            {
                var quest = Refresh(character).FirstOrDefault(q => q.Kind == Chain && q.State == Active);
                if (quest == null) return new QuestActionResult { Error = "unknown" };
                if (quest.Objective != Talk || !string.Equals(quest.Target, npc, StringComparison.OrdinalIgnoreCase))
                    return new QuestActionResult { Error = "notstep", Quest = Info(quest) };
                quest.Progress = quest.Amount;
                var info = Info(quest);
                info.Progress = quest.Amount;
                StepDone(character, quest);
                return new QuestActionResult { Ok = true, Quest = info };
            }
        }

        /// <summary>Gives up a taken quest (an offer taken back is gone for the day; a chain begins again from the start).</summary>
        public QuestActionResult Abandon(SessionToken token, Guid characterId, Guid questId)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new QuestActionResult { Error = "notinsession" };
            lock (mutex)
            {
                var quest = Refresh(character).FirstOrDefault(q => q.Id == questId);
                if (quest == null || quest.State != Active) return new QuestActionResult { Error = "unknown" };
                quest.State = Abandoned;
                if (quest.Kind == Chain) quest.Expires = DateTime.UtcNow; // cleared away with the old rows
                QuestTracker.Achievements?.Add(character, "quitter", 1);
                return new QuestActionResult { Ok = true, Quest = Info(quest) };
            }
        }

        // ---- Ravebridge ------------------------------------------------------------------------------------

        /// <summary>
        /// A streamer's real character finished one of the Ravebridge island's quests (the game tracks the steps): pays
        /// the coins and returns the experience for the game to add, scaled to the character (RavebridgeQuestRewards).
        /// Each quest pays a character once; a bounty pays again only once its cooldown has passed. A row (kind
        /// Ravebridge) keeps what was paid and when.
        /// </summary>
        public RavebridgeQuestReward ClaimRavebridge(SessionToken token, Guid characterId, string key)
        {
            var character = CharacterOf(token, characterId);
            if (character == null) return new RavebridgeQuestReward { Error = "notinsession" };
            var quest = RavebridgeQuestRewards.Get(key);
            if (quest == null) return new RavebridgeQuestReward { Error = "unknown" };
            var skills = gameData.GetCharacterSkills(character.SkillsId);
            if (skills == null) return new RavebridgeQuestReward { Error = "unknown" };

            lock (mutex)
            {
                var now = DateTime.UtcNow;
                var paid = gameData.GetCharacterQuests(character.Id).Where(q => q.Kind == Ravebridge && q.Key == key).ToList();
                if (!quest.Bounty && paid.Count > 0) return new RavebridgeQuestReward { Error = "done" };
                if (quest.Bounty && paid.Any(q => q.Expires > now)) return new RavebridgeQuestReward { Error = "cooldown" };

                var exp = RavebridgeQuestRewards.Exp(quest, skills);
                // skills at the highest level gain nothing: their shares come as experience books, given below
                var maxed = RavebridgeQuestRewards.Shares(quest)
                    .Where(s => ExperienceBooks.CategoryOf(s.Skill) != null && (skills.GetSkill(s.Skill)?.Level ?? 0) >= GameMath.MaxLevel).ToList();
                foreach (var s in maxed) exp.Remove(s.Skill);
                var coins = RavebridgeQuestRewards.Coins(quest, skills);
                var main = exp.Count > 0 ? exp.OrderByDescending(e => e.Value).First().Key : -1;
                gameData.Add(new CharacterQuest
                {
                    Id = Guid.NewGuid(),
                    CharacterId = character.Id,
                    Key = key,
                    Kind = Ravebridge,
                    Period = DayOf(now),
                    Objective = "ravebridge",
                    Skill = -1,
                    Amount = 1,
                    Progress = 1,
                    State = Done,
                    RewardCoins = coins,
                    RewardExp = exp.Values.Sum(),
                    RewardSkill = main,
                    Offered = now,
                    Accepted = now,
                    Completed = now,
                    // a bounty's row runs out with its cooldown (a little early, for the game's clock) and goes a week
                    // later with the old rows; a quest's stays, it pays once
                    Expires = quest.Bounty ? now.AddMinutes(quest.CooldownMinutes * 0.9) : Never,
                });
                var resources = gameData.GetResources(character);
                if (resources != null && coins > 0) resources.Coins += coins;
                // both cows' bells taken: RavenMMO's too, and he is not a cow
                if (key == "cows") QuestTracker.Achievements?.Add(character, QuestTracker.NotTheBellAchievement, 1);
                // a story quest, paid once, now and then comes with an egg: the island's training dummies have been busy
                RavenNest.Combat.PetSpecies egg = null;
                try
                {
                    if (!quest.Bounty) egg = PetEggRewards.Roll(gameData, inventoryProvider, character.Id, RavenNest.Combat.EggSource.Ravebridge, RavenNest.Combat.PetEggs.RavebridgeStoryChance, Random.Shared);
                }
                catch (Exception exc)
                {
                    logger.LogError("Could not give a Ravebridge egg to " + character.Name + ": " + exc);
                }
                string books = null;
                try
                {
                    books = GiveRavebridgeBooks(character, maxed);
                }
                catch (Exception exc)
                {
                    logger.LogError("Could not give " + character.Name + " the experience books of a Ravebridge quest: " + exc);
                }
                gameData.Touch();
                return new RavebridgeQuestReward { Ok = true, Coins = coins, Exp = exp, Egg = egg?.EggName, Books = books };
            }
        }

        /// <summary>
        /// Books for the shares of a Ravebridge quest that went to skills at the highest level, per category. A share
        /// too small for a book (a bounty's hundredth of a level) is the chance of a small one, so it adds up the same.
        /// </summary>
        /// <returns>The books as the game says them, or null for none.</returns>
        private string GiveRavebridgeBooks(Character character, List<(int Skill, double Share)> maxed)
        {
            if (maxed == null || maxed.Count == 0) return null;
            var parts = new List<string>();
            foreach (var group in maxed.GroupBy(s => ExperienceBooks.CategoryOf(s.Skill)))
            {
                var books = new int[ExperienceBooks.Sizes.Length];
                foreach (var (_, share) in group)
                {
                    var b = ExperienceBooks.For(share);
                    if (!ExperienceBooks.Any(b) && Random.Shared.NextDouble() < share / ExperienceBooks.SmallShare) b[ExperienceBooks.Small] = 1;
                    for (var i = 0; i < books.Length; ++i) books[i] += b[i];
                }
                if (!ExperienceBooks.Any(books)) continue;
                GiveBooks(character, group.Key, books);
                parts.Add(ExperienceBooks.Describe(group.Key, books));
            }
            return parts.Count > 0 ? string.Join(" and a ", parts) : null;
        }

        // ---- Progress -------------------------------------------------------------------------------------

        internal void Progress(Character character, string objective, int skill, long amount, string target = null)
        {
            if (character == null || amount <= 0) return;
            try
            {
                var quests = gameData.GetCharacterQuests(character.Id);
                if (quests.Count == 0) return;

                lock (mutex)
                {
                    var now = DateTime.UtcNow;
                    foreach (var q in quests.ToList())
                    {
                        if (q.State != Active || q.Objective != objective || (q.Skill >= 0 && skill >= 0 && q.Skill != skill)) continue;
                        // a tower kill that names a monster counts that monster only
                        if (objective == TowerKill && !string.IsNullOrEmpty(q.Target) && !string.Equals(q.Target, target, StringComparison.OrdinalIgnoreCase)) continue;
                        if (q.Expires <= now) { q.State = Expired; continue; }

                        q.Progress = Math.Min(q.Amount, q.Progress + amount);
                        if (q.Progress < q.Amount) continue;
                        if (q.Kind == Chain)
                        {
                            StepDone(character, q);
                            continue;
                        }

                        q.State = Done;
                        q.Completed = now;
                        Reward(character, q, 0, null);
                    }
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Quest progress failed for " + character.Name + ": " + exc);
            }
        }

        /// <summary>A chain's step is done: on to the next, or the chain is finished and pays out.</summary>
        private void StepDone(Character character, CharacterQuest quest)
        {
            var definition = QuestChains.Get(quest.Key);
            var done = quest.Step;
            if (definition != null && quest.Step + 1 < definition.Steps.Length)
            {
                SetStep(quest, definition, quest.Step + 1, gameData.GetCharacterSkills(character.SkillsId));
                Tell(character, quest, done, null);
                return;
            }

            quest.State = Done;
            quest.Completed = DateTime.UtcNow;
            var session = gameData.GetSessionByCharacterId(character.Id);
            var decor = session != null ? decorManager.UnlockForQuest(session.Id, quest.Key) : null;
            // the shipwright's chain ends with the character's own boat (docs/own-boats.md in the game)
            if (quest.Key == "shipwright") GiveBoat(character);
            // a tower town's chain ends with an item found nowhere else; a pet egg (the speckled egg) is given whatever
            // eggs the character has already, soulbound like the other chain rewards
            if (definition?.RewardItem != null && !GiveEgg(character, definition.RewardItem)) GiveOnce(character, definition.RewardItem, quest.Key);
            if (definition?.RewardItems != null) foreach (var reward in definition.RewardItems) GiveOnce(character, reward, quest.Key);
            // a festival chain pays a pouch of its event's tokens to every character that finishes it (SeasonalTokens.ForChain);
            // it was once an account until 2026-12-14 (Spade on Discord: none for his second and third characters)
            if (definition != null && SeasonalTokens.ForChain(definition.Key) > 0)
                GiveTokens(character, definition.Event, SeasonalTokens.ForChain(definition.Key));
            Reward(character, quest, done, decor);
            QuestTracker.Achievements?.Set(character, "storyteller",
                gameData.GetCharacterQuests(character.Id).Count(q => q.Kind == Chain && q.State == Done));
        }

        /// <summary>
        /// The Rowboat, soulbound (decided 2026-10-26), unless the character has one already. It waits in the inventory
        /// unequipped; equipped, !sail takes it instead of the ferry. The inventory feed tells the game.
        /// </summary>
        private void GiveBoat(Character character)
        {
            var rowboat = gameData.GetKnownItems().Rowboat;
            var inventory = inventoryProvider.Get(character.Id);
            if (rowboat == null || inventory == null) return;
            if (inventory.GetAllItems().Any(i => i.ItemId == rowboat.Id)) return;
            inventory.AddItem(rowboat.Id, 1, equipped: false, soulbound: true);
        }

        /// <summary>A pet egg by its name, soulbound, always; false when the name is not an egg's.</summary>
        private bool GiveEgg(Character character, string itemName)
        {
            var species = RavenNest.Combat.PetEggs.FindEgg(itemName);
            if (species == null || !string.Equals(species.EggName, itemName, StringComparison.OrdinalIgnoreCase)) return false;
            var itemId = RavenNest.Combat.PetEggs.ItemId(species.Id);
            if (gameData.GetItem(itemId) == null) return false;
            inventoryProvider.Get(character.Id)?.AddItem(itemId, 1, equipped: false, soulbound: true);
            return true;
        }

        /// <summary>
        ///     A chain's item by its name, soulbound, unless the account already holds one for every character of it
        ///     that finished the chain. Counted over the account (its characters and its bank), not the character:
        ///     players move keepsakes between their characters, and one that held another's when it finished got
        ///     none of its own (Spade on Discord, 2026-12-08: no Oolongs Jade Charm for the second character).
        /// </summary>
        private void GiveOnce(Character character, string itemName, string chainKey)
        {
            // item names hold no apostrophes, whatever the chain calls its reward: "Woolly's Bell" found no item and
            // the chain gave nothing
            var item = gameData.GetItems().FirstOrDefault(i => GameData.IsItemName(i.Name, itemName));
            var inventory = inventoryProvider.Get(character.Id);
            if (item == null)
            {
                logger.LogError("Quest reward: no item is named '{Item}', nothing was given to {Character}.", itemName, character.Name);
                return;
            }
            if (inventory == null)
            {
                logger.LogError("Quest reward: no inventory for {Character}, {Item} was not given.", character.Name, item.Name);
                return;
            }
            var held = 0L;
            var finished = 0;
            foreach (var c in gameData.GetCharactersByUserId(character.UserId))
            {
                if (gameData.GetCharacterQuests(c.Id).Any(q => q.Kind == Chain && q.State == Done && q.Key == chainKey)) finished++;
                var items = c.Id == character.Id ? inventory : inventoryProvider.Get(c.Id);
                if (items != null) held += items.GetAllItems().Where(i => i.ItemId == item.Id).Sum(i => Math.Max(1, i.Amount));
            }
            held += gameData.GetUserBankItems(character.UserId).Where(b => b.ItemId == item.Id).Sum(b => Math.Max(1, b.Amount));
            if (held >= Math.Max(1, finished))
            {
                logger.LogInformation("Quest reward: {Character}'s account holds {Held} {Item} for {Finished} finished chain(s), none given.", character.Name, held, item.Name, finished);
                return;
            }
            // a second character missed the Oolongs Jade Charm once (Spade on Discord, 2026-12-08) and nothing said why:
            // a write the data layer turns down is logged now
            if (!inventory.TryAddItem(item.Id, 1, out _, equipped: false, soulbound: true))
                logger.LogError("Quest reward: {Item} could not be saved for {Character}.", item.Name, character.Name);
            else
                logger.LogInformation("Quest reward: {Character} (#{Index}) got {Item}.", character.Name, character.CharacterIndex, item.Name);
        }

        /// <summary>
        ///     Chain rewards found nowhere on the account (not on its characters, in its bank or sold to the vendor) in the
        ///     production backup of 2026-12-09. Most were keepsakes moved between characters before
        ///     <see cref="GiveOnce"/> counted the account. Spade's charm went out at the deploy of 2026-12-09; the owner
        ///     asked for the rest the same day.
        /// </summary>
        private static readonly (string Name, int Index, string Chain, string[] Items)[] MissedChainRewards =
        {
            ("spadeoftwohearts", 0, "teatime", new[] { "Oolongs Jade Charm" }),
            ("shadowsakana", 0, "lanterns", new[] { "Wicks Ghostlight" }),
            ("kingdomluan", 0, "honest", new[] { "Golden Axe", "Silver Axe" }),
            ("protagonist_of_entropia", 0, "honest", new[] { "Golden Axe", "Silver Axe" }),
        };

        /// <summary>
        ///     Gives the <see cref="MissedChainRewards"/>. Runs at start until 2026-12-12, then never. Nothing is given
        ///     once the account holds one per finished chain (<see cref="GiveOnce"/>), or if the account sold that item
        ///     to the vendor since the backup, so a restart cannot give a second one.
        /// </summary>
        /// <summary>The event a seasonal quest belongs to, by its template ("christmas_wood": christmas).</summary>
        private static string EventOf(CharacterQuest quest) => Catalog.FirstOrDefault(t => t.Key == quest.Key)?.Event;

        private RavenNest.DataModels.Item TokenOf(string ev)
        {
            var known = gameData.GetKnownItems();
            return ev == "christmas" ? known.ChristmasToken : ev == "halloween" ? known.HalloweenToken : null;
        }

        private string TokenName(string ev) => TokenOf(ev)?.Name;

        private void GiveTokens(Character character, string ev, int amount)
        {
            try
            {
                var token = TokenOf(ev);
                if (token == null || amount <= 0) return;
                inventoryProvider.Get(character.Id)?.AddItem(token.Id, amount);
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give " + character.Name + " seasonal tokens: " + exc.Message);
            }
        }


        /// <summary>
        /// Once (a server setting marks it), for the experience quests offered or taken and not run out yet
        /// (2026-12-14): one that asks for Slayer experience asks for another skill the same way (Slayer only comes from
        /// raids and dungeons; progress starts over in the new skill), and one that asks for more than its minutes of
        /// training give now (ExpMinutes) asks for that (high levels were asked for more than a day's training).
        /// </summary>
        public void FixExpQuestAmounts()
        {
            const string marker = "fix:exp-quest-amounts:2026-12-14";
            var setting = gameData.GetOrCreateServerSettings(marker);
            if (setting.Value == "done") return;
            var changed = 0;
            try
            {
                var now = DateTime.UtcNow;
                var slayer = (int)Skill.Slayer;
                lock (mutex)
                {
                    bool Open(CharacterQuest q) => q.Objective == Exp && (q.State == Offered || q.State == Active) && q.Expires > now && ExpMinutes.ContainsKey(q.Key);
                    foreach (var character in gameData.GetCharacters(c => gameData.GetCharacterQuests(c.Id).Any(Open)))
                    {
                        var skills = gameData.GetCharacterSkills(character.SkillsId);
                        if (skills == null) continue;
                        foreach (var q in gameData.GetCharacterQuests(character.Id))
                        {
                            if (!Open(q)) continue;
                            if (q.Skill != slayer)
                            {
                                var amount = ExpAmount(skills, (Skill)q.Skill, ExpMinutes[q.Key]);
                                if (amount >= q.Amount) continue;
                                logger.LogInformation("Exp quest " + q.Key + " of " + character.Name + " #" + character.CharacterIndex + " in " + (Skill)q.Skill + ": " + q.Amount + " -> " + amount + ".");
                                q.Amount = amount;
                                changed++;
                                continue;
                            }
                            var template = Catalog.FirstOrDefault(t => t.Key == q.Key);
                            if (template == null || !Trainable(skills).Any()) continue;
                            var (skill, newAmount, rewardSkill) = template.Make(skills, new Random(Seed(character.Id, q.Period + "slayer")));
                            q.Skill = skill;
                            q.Amount = newAmount;
                            q.Progress = 0;
                            q.RewardSkill = rewardSkill;
                            q.RewardExp = RewardExpFor(skills, rewardSkill, q.Kind);
                            logger.LogInformation("Slayer exp quest " + q.Key + " of " + character.Name + " #" + character.CharacterIndex + " now asks for " + (Skill)skill + " (" + newAmount + ").");
                            changed++;
                        }
                    }
                }
                setting.Value = "done";
                logger.LogWarning("Fixed " + changed + " experience quests (Slayer ones given another skill, the rest asked for their minutes of training).");
            }
            catch (Exception exc)
            {
                logger.LogError("Could not fix the experience quests (" + changed + " changed): " + exc);
                if (changed > 0) setting.Value = "done";
            }
        }

        /// <summary>
        /// Once (a server setting marks it): the sleigh chain's pouch for every character that finished it but got none.
        /// Until 2026-12-14 it paid once an account (live, and the earlier grant below went to each account's first
        /// character), so every finisher but the account's first is owed it. Runs after <see cref="GiveEarlierChainTokens"/>.
        /// </summary>
        public void GiveSleighTokensToEveryCharacter()
        {
            const string marker = "grant:chain-tokens:sleigh:2026:every-character";
            var setting = gameData.GetOrCreateServerSettings(marker);
            if (setting.Value == "done") return;
            var given = 0;
            try
            {
                var amount = SeasonalTokens.ForChain("sleigh");
                DateTime Finished(Character c) => gameData.GetCharacterQuests(c.Id).First(q => q.Kind == Chain && q.State == Done && q.Key == "sleigh").Completed ?? DateTime.MinValue;
                var owed = gameData.GetCharacters(c => gameData.GetCharacterQuests(c.Id).Any(q => q.Kind == Chain && q.State == Done && q.Key == "sleigh"))
                    .GroupBy(c => c.UserId)
                    .SelectMany(g => g.OrderBy(Finished).Skip(1))
                    .ToList();
                foreach (var character in owed)
                {
                    GiveTokens(character, "christmas", amount);
                    logger.LogInformation("Sleigh chain tokens: gave " + amount + " to " + character.Name + " #" + character.CharacterIndex + ".");
                    given++;
                }
                setting.Value = "done";
                logger.LogWarning("Gave the sleigh chain's " + amount + " Christmas Tokens to " + given + " characters that got none (once an account before).");
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give the sleigh chain tokens to every character (" + given + " given): " + exc);
                if (given > 0) setting.Value = "done"; // never twice
            }
        }

        /// <summary>
        /// Once (a server setting marks it): accounts that finished a festival chain before it paid tokens get its pouch,
        /// on the character that finished it first (2026-12-13, the sleigh chain's 10 Christmas Tokens).
        /// </summary>
        public void GiveEarlierChainTokens()
        {
            const string marker = "grant:chain-tokens:sleigh:2026";
            var setting = gameData.GetOrCreateServerSettings(marker);
            if (setting.Value == "done") return;
            var given = 0;
            try
            {
                var amount = SeasonalTokens.ForChain("sleigh");
                var firsts = gameData.GetCharacters(c => gameData.GetCharacterQuests(c.Id).Any(q => q.Kind == Chain && q.State == Done && q.Key == "sleigh"))
                    .GroupBy(c => c.UserId)
                    .Select(g => g.OrderBy(c => gameData.GetCharacterQuests(c.Id).First(q => q.Kind == Chain && q.State == Done && q.Key == "sleigh").Completed).First())
                    .ToList();
                foreach (var character in firsts)
                {
                    GiveTokens(character, "christmas", amount);
                    given++;
                }
                setting.Value = "done";
                logger.LogWarning("Gave the sleigh chain's " + amount + " Christmas Tokens to " + given + " accounts that finished it earlier.");
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give the earlier sleigh chain tokens (" + given + " given): " + exc);
                if (given > 0) setting.Value = "done"; // never twice
            }
        }

        /// <summary>
        /// Once (a server setting marks it): the second token of this festival's dungeon drops that told two and added one
        /// (GameManager.GetDungeonRewardsAsync, until 2026-12-16). The server's own log names every one of them. They go
        /// to the account's character that played last, so they are in an inventory in use.
        /// </summary>
        public void GiveMissingSecondTokens()
        {
            const string marker = "grant:second-tokens:christmas:2026";
            var setting = gameData.GetOrCreateServerSettings(marker);
            if (setting.Value == "done") return;
            var given = 0;
            var players = 0;
            try
            {
                var file = Path.Combine(FolderPaths.LogsPath, typeof(GameManager).FullName + ".log");
                if (!File.Exists(file))
                {
                    logger.LogError("Missing second tokens: no log at " + file + ", nothing given.");
                    return;
                }

                var owed = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var name = ShortedTokenPlayer(line);
                        if (name == null) continue;
                        owed[name] = owed.TryGetValue(name, out var n) ? n + 1 : 1;
                    }
                }

                var byName = gameData.GetCharacters(c => c.Name != null && owed.ContainsKey(c.Name)).ToLookup(c => c.Name, StringComparer.OrdinalIgnoreCase);
                foreach (var (name, amount) in owed)
                {
                    var character = byName[name].OrderByDescending(c => c.LastUsed ?? DateTime.MinValue).FirstOrDefault();
                    if (character == null)
                    {
                        logger.LogWarning("Missing second tokens: no character is named " + name + " any more (" + amount + " owed).");
                        continue;
                    }
                    GiveTokens(character, "christmas", amount);
                    logger.LogInformation("Missing second tokens: gave " + amount + " to " + character.Name + " #" + character.CharacterIndex + ".");
                    given += amount;
                    players++;
                }
                setting.Value = "done";
                logger.LogWarning("Gave " + given + " Christmas Tokens back to " + players + " of " + owed.Count + " players whose dungeon drops told two and gave one.");
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give the missing second tokens (" + given + " given): " + exc);
                if (given > 0) setting.Value = "done"; // never twice
            }
        }

        /// <summary>The player of a log line about a dungeon drop this festival that told two Christmas Tokens and gave one; null for any other line.</summary>
        public static string ShortedTokenPlayer(string line)
        {
            const string drop = "Token Drop from Dungeon: Christmas Token, Player: ";
            const string two = ", Amount: 2.";
            if (line == null || !line.StartsWith("[2026-12-", StringComparison.Ordinal)) return null;
            var at = line.IndexOf(drop, StringComparison.Ordinal);
            if (at < 0) return null;
            at += drop.Length;
            var end = line.IndexOf(two, at, StringComparison.Ordinal);
            return end > at ? line.Substring(at, end - at) : null;
        }

        public void GiveMissedChainRewards()
        {
            if (DateTime.UtcNow >= new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)) return; // moved from Dec 12: not deployed by then
            var since = new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc);
            foreach (var (name, index, chain, items) in MissedChainRewards)
            {
                try
                {
                    var character = gameData.GetCharacters(c => c.CharacterIndex == index && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
                    if (character == null) continue;
                    if (!gameData.GetCharacterQuests(character.Id).Any(q => q.Kind == Chain && q.State == Done && q.Key == chain)) continue;
                    var account = gameData.GetCharactersByUserId(character.UserId).Select(c => c.Id).ToHashSet();
                    var sales = gameData.GetVendorTransactions(since, DateTime.UtcNow).Where(t => !t.TransactionType && account.Contains(t.CharacterId)).ToList();
                    foreach (var itemName in items)
                    {
                        var item = gameData.GetItems().FirstOrDefault(i => GameData.IsItemName(i.Name, itemName));
                        if (item == null || sales.Any(t => t.ItemId == item.Id)) continue;
                        GiveOnce(character, itemName, chain);
                    }
                }
                catch (Exception exc)
                {
                    logger.LogError("Missed chain reward for " + name + ": " + exc.Message);
                }
            }
        }

        private static void SetStep(CharacterQuest quest, QuestChains.Chain definition, int index, Skills skills)
        {
            var step = definition.Steps[index];
            var amount = step.Amount;
            if (step.Share > 0)
            {
                // experience as a share of the skill's next level, from the level now; a skill at the highest level
                // gains none, so the step asks for something else
                var level = skills?.GetSkill(step.Skill)?.Level ?? 1;
                if (level >= GameMath.MaxLevel && step.Else != null)
                {
                    step = step.Else;
                    amount = step.Amount;
                }
                else
                {
                    amount = Math.Max(100, (long)(GameMath.ExperienceForLevel(Math.Min(level + 1, GameMath.MaxLevel)) * step.Share));
                }
            }

            quest.Step = index;
            quest.Objective = step.Objective;
            quest.Skill = step.Skill;
            quest.Amount = amount;
            quest.Target = step.Target;
            quest.Progress = 0;
        }

        /// <summary>A sequel whose first chain the character has not finished.</summary>
        private static bool IsLocked(QuestChains.Chain definition, IReadOnlyList<CharacterQuest> quests) =>
            definition.Requires != null && !quests.Any(q => q.Kind == Chain && q.Key == definition.Requires && q.State == Done);

        /// <summary>Pays the coins, counts the streak and tells the game, which adds the experience and says so.</summary>
        private void Reward(Character character, CharacterQuest quest, int stepDone, string decor)
        {
            var stats = StatsOf(character);
            var today = DayOf(DateTime.UtcNow);
            // the daily streak's bonus as the quest showed it until now (Info), before this daily adds to the streak:
            // what was shown is what is paid. Until 2026-11-21 it was shown and never paid.
            var bonus = StreakBonus(quest, stats);
            if (quest.Kind == Daily)
            {
                if (stats.LastDailyDay != today)
                {
                    stats.DailyStreak = stats.LastDailyDay == DayOf(DateTime.UtcNow.AddDays(-1)) ? stats.DailyStreak + 1 : 1;
                    stats.LastDailyDay = today;
                }
                stats.DailiesCompleted++;
                QuestTracker.Achievements?.Add(character, "quester", 1);
            }
            else if (quest.Kind == Weekly)
            {
                stats.WeekliesCompleted++;
            }

            var resources = gameData.GetResources(character);
            if (resources != null) resources.Coins += (long)(quest.RewardCoins * bonus);

            // a seasonal quest pays its event's token too (2026-12-13), said with the reward (InfoWith)
            if (quest.Kind == Seasonal) GiveTokens(character, EventOf(quest), SeasonalTokens.PerSeasonalQuest);

            // a reward skill at the highest level gains nothing more: its experience comes as books of the skill's
            // category (ExperienceBooks), read for another skill of it. Info names them and leaves the experience out,
            // so the game adds none.
            try
            {
                var books = BooksFor(character, quest, bonus);
                if (books.Category != null) GiveBooks(character, books.Category, books.Books);
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give " + character.Name + " the experience books of a quest: " + exc);
            }

            // the skill trees' free respec (combat v2): every weekly and every finished chain gives a Tome of Forgetting
            if (GivesTome(quest))
            {
                var tome = gameData.GetItems().FirstOrDefault(x => x.Name == SkillTreeManager.TomeOfForgetting);
                if (tome != null) inventoryProvider.Get(character.Id)?.AddItem(tome.Id, amount: 1);
            }

            // eggs (docs/battle-pets-design.md in the game): now and then a weekly or a seasonal quest; days played in a
            // row give theirs in QuestProcessor
            string egg = null;
            try
            {
                var rng = Random.Shared;
                RavenNest.Combat.PetSpecies found = null;
                if (quest.Kind == Weekly) found = PetEggRewards.Roll(gameData, inventoryProvider, character.Id, RavenNest.Combat.EggSource.Quest, RavenNest.Combat.PetEggs.WeeklyChance, rng);
                else if (quest.Kind == Seasonal) found = PetEggRewards.Roll(gameData, inventoryProvider, character.Id, RavenNest.Combat.EggSource.Quest, RavenNest.Combat.PetEggs.SeasonalChance, rng);
                egg = found?.EggName;
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give a quest egg to " + character.Name + ": " + exc);
            }

            gameData.Touch();
            Tell(character, quest, stepDone, decor, egg, bonus);
        }

        /// <summary>Weeklies and finished chains give a Tome of Forgetting (a free skill tree respec).</summary>
        private static bool GivesTome(CharacterQuest quest) => quest.Kind == Weekly || quest.Kind == Chain;

        // ---- Experience books --------------------------------------------------------------------------------

        /// <summary>The share of the reward skill's next level a quest's experience is.</summary>
        private static double ShareOf(CharacterQuest quest)
        {
            switch (quest.Kind)
            {
                case Chain: return ChainShare * (QuestChains.Get(quest.Key)?.Grand == true ? GrandFactor : 1.0);
                case Weekly: return DailyShare * WeeklyFactor;
                case Seasonal: return DailyShare * SeasonalFactor;
                default: return DailyShare;
            }
        }

        /// <summary>
        /// The books a quest pays in place of its experience, when the character's reward skill is at the highest level
        /// now: the same share of a level, in books of the skill's category. No category when it pays experience.
        /// </summary>
        /// <param name="bonus">The daily streak's bonus on the share (<see cref="StreakBonus"/>), 1 for none.</param>
        private (ExperienceBooks.Category Category, int[] Books) BooksFor(Character character, CharacterQuest quest, double bonus = 1.0)
        {
            if (character == null || quest.RewardExp <= 0 || quest.RewardSkill < 0 || quest.Kind == Ravebridge) return default;
            var category = ExperienceBooks.CategoryOf(quest.RewardSkill);
            if (category == null || !IsMaxed(character, quest.RewardSkill)) return default;
            return (category, ExperienceBooks.For(ShareOf(quest) * bonus));
        }

        private bool IsMaxed(Character character, int skillIndex)
        {
            var skills = gameData.GetCharacterSkills(character.SkillsId);
            return skills != null && (skills.GetSkill(skillIndex)?.Level ?? 0) >= GameMath.MaxLevel;
        }

        /// <summary>Books into the inventory (bound by their item); the inventory feed tells the game.</summary>
        /// <param name="books">How many of each size (ExperienceBooks.For).</param>
        private void GiveBooks(Character character, ExperienceBooks.Category category, int[] books)
        {
            var inventory = inventoryProvider.Get(character.Id);
            if (inventory == null || books == null) return;
            for (var size = 0; size < books.Length; ++size)
            {
                var count = books[size];
                if (count <= 0) continue;
                var name = ExperienceBooks.Get(category, size).Name;
                var item = gameData.GetItems().FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
                if (item == null)
                {
                    logger.LogError("The item " + name + " is missing: " + character.Name + " got no book for a quest.");
                    continue;
                }
                inventory.AddItem(item.Id, amount: count);
            }
        }

        /// <param name="egg">An egg found with the reward (its name), said with the reward's item.</param>
        /// <param name="paidBonus">The streak bonus a finished daily was paid with, so the game adds and says the same.</param>
        private void Tell(Character character, CharacterQuest quest, int stepDone, string decor, string egg = null, double? paidBonus = null)
        {
            var session = gameData.GetSessionByCharacterId(character.Id);
            if (session == null) return;
            var stats = gameData.GetCharacterQuestStats(character.Id);
            var info = InfoWith(quest, paidBonus);
            // the game says " and a {item}": a second one joins the first the same way
            if (!string.IsNullOrEmpty(egg)) info.RewardItem = string.IsNullOrEmpty(info.RewardItem) ? egg : info.RewardItem + " and a " + egg;
            gameData.EnqueueGameEvent(gameData.CreateSessionEvent(GameEventType.QuestCompleted, session,
                new QuestCompleted { CharacterId = character.Id, Quest = info, Streak = stats?.DailyStreak ?? 0, StepDone = stepDone, DecorUnlocked = decor }));
        }

        // ---- Offers ----------------------------------------------------------------------------------------

        /// <summary>
        /// The character's quests, with yesterday's (or last week's) left behind as expired and today's offers, this
        /// week's quest and today's seasonal quest made if there are none yet.
        /// </summary>
        private IReadOnlyList<CharacterQuest> Refresh(Character character)
        {
            var now = DateTime.UtcNow;
            var quests = gameData.GetCharacterQuests(character.Id);
            foreach (var q in quests.ToList())
            {
                if ((q.State == Offered || q.State == Active) && q.Expires <= now) q.State = Expired;

                // four rows a day add up: what ended over a week ago goes (the streak and the counts are kept apart;
                // finished chains never run out, so they stay)
                if (q.State != Active && q.Expires < now.AddDays(-7)) gameData.Remove(q);
            }

            var day = DayOf(now);
            var week = WeekOf(now);
            var season = VillageDecorManager.Events.Select(e => e.Key).FirstOrDefault(e => VillageDecorManager.IsRunning(e, now));
            quests = gameData.GetCharacterQuests(character.Id);
            var hasToday = quests.Any(q => q.Kind == Daily && q.Period == day);
            var hasWeek = quests.Any(q => q.Kind == Weekly && q.Period == week);
            var hasSeason = season == null || quests.Any(q => q.Kind == Seasonal && q.Period == day);
            if (hasToday && hasWeek && hasSeason) return quests;

            var skills = gameData.GetCharacterSkills(character.SkillsId);
            if (skills == null) return quests;

            // tower quests are for characters who have climbed: a stream that never opens the tower is not asked for it
            var climbs = gameData.GetCharacterAchievements(character.Id).Any(a => a.Key == "climber" && a.Progress > 0);

            if (!hasToday)
            {
                var random = new Random(Seed(character.Id, day));
                var expires = now.Date.AddDays(1);
                var picked = Catalog.Where(t => t.Kind == Daily && (climbs || !t.Tower) && t.Fits(skills, random)).OrderBy(t => random.Next()).Take(DailyOffers).ToList();
                for (var i = 0; i < picked.Count; ++i)
                {
                    gameData.Add(Make(character, skills, picked[i], random, day, i, expires));
                }
            }

            if (!hasWeek)
            {
                var random = new Random(Seed(character.Id, week));
                var daysToMonday = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
                var expires = now.Date.AddDays(daysToMonday == 0 ? 7 : daysToMonday);
                var weekly = Catalog.Where(t => t.Kind == Weekly && (climbs || !t.Tower) && t.Fits(skills, random)).OrderBy(t => random.Next()).First();
                gameData.Add(Make(character, skills, weekly, random, week, 0, expires));
            }

            if (!hasSeason)
            {
                var random = new Random(Seed(character.Id, day + season));
                var seasonal = Catalog.Where(t => t.Kind == Seasonal && t.Event == season && t.Fits(skills, random)).OrderBy(t => random.Next()).FirstOrDefault();
                if (seasonal != null) gameData.Add(Make(character, skills, seasonal, random, day, 0, now.Date.AddDays(1)));
            }

            return gameData.GetCharacterQuests(character.Id);
        }

        private CharacterQuest Make(Character character, Skills skills, Template template, Random random, string period, int slot, DateTime expires)
        {
            var (skill, amount, rewardSkill) = template.Make(skills, random);

            // coins and experience grow with the character: the average level, and a share of the reward skill's
            // next level; a weekly quest pays about six dailies, a seasonal one one and a half
            var average = skills.GetSkills().Average(x => x.Level);
            var factor = template.Kind == Weekly ? WeeklyFactor : template.Kind == Seasonal ? SeasonalFactor : 1.0;
            return new CharacterQuest
            {
                Id = Guid.NewGuid(),
                CharacterId = character.Id,
                Key = template.Key,
                Kind = template.Kind,
                Period = period,
                Slot = slot,
                Objective = template.Objective,
                Skill = skill,
                Amount = amount,
                State = Offered,
                RewardCoins = (long)Math.Round((300 + average * 15) * factor / 10) * 10,
                RewardExp = RewardExpFor(skills, rewardSkill, template.Kind),
                RewardSkill = rewardSkill,
                Offered = DateTime.UtcNow,
                Expires = expires,
            };
        }

        /// <summary>A share of the reward skill's next level: a weekly quest pays about six dailies, a seasonal one one and a half.</summary>
        private static double RewardExpFor(Skills skills, int rewardSkill, int kind)
        {
            var factor = kind == Weekly ? WeeklyFactor : kind == Seasonal ? SeasonalFactor : 1.0;
            var rewardLevel = skills.GetSkill(rewardSkill)?.Level ?? 1;
            return Math.Round(GameMath.ExperienceForLevel(Math.Min(rewardLevel + 1, GameMath.MaxLevel)) * DailyShare * factor);
        }

        /// <summary>Whether the session's game has the chain's texts (<see cref="QuestChains.Chain.MinClient"/>).</summary>
        private bool ClientKnows(SessionToken token, QuestChains.Chain chain)
        {
            if (chain.MinClient == null) return true;
            // the website: whether the released game has it
            if (token == null) return gameData.GetClientVersion() >= GameVersion.Parse(chain.MinClient);
            var version = gameData.GetSessionState(token.SessionId)?.ClientVersion;
            if (string.IsNullOrEmpty(version)) version = token.ClientVersion;
            return GameVersion.TryParse(version, out var parsed) && parsed >= GameVersion.Parse(chain.MinClient);
        }

        private QuestChainInfo[] Chains(IReadOnlyList<CharacterQuest> quests, SessionToken token)
        {
            var now = DateTime.UtcNow;
            // a chain the game has no texts for is left out, unless the character is on it or has finished it
            return QuestChains.All.Where(c => ClientKnows(token, c) || quests.Any(q => q.Kind == Chain && q.Key == c.Key && q.State != Abandoned)).Select(c =>
            {
                var done = quests.Any(q => q.Kind == Chain && q.Key == c.Key && q.State == Done);
                var active = quests.FirstOrDefault(q => q.Kind == Chain && q.Key == c.Key && q.State == Active);
                var state = done ? Done : active != null ? Active : c.Event != null && !VillageDecorManager.IsRunning(c.Event, now) ? NotNow
                    : IsLocked(c, quests) ? Locked : Offered;
                return new QuestChainInfo
                {
                    Key = c.Key, State = state, Step = active?.Step ?? (done ? c.Steps.Length : 0), Steps = c.Steps.Length,
                    Event = c.Event, RewardTitle = c.Key, RewardDecor = DecorOf(c.Key), Town = c.Town, RewardItem = c.RewardText,
                };
            }).ToArray();
        }

        // ---- Helpers ---------------------------------------------------------------------------------------

        private QuestInfo Info(CharacterQuest q) => InfoWith(q, null);

        /// <param name="paidBonus">
        /// The streak bonus a quest was just paid with (Reward). Without it a daily not finished yet shows the bonus it
        /// would pay now, and a finished one its plain reward.
        /// </param>
        private QuestInfo InfoWith(CharacterQuest q, double? paidBonus)
        {
            // the daily streak adds to what a daily pays out, shown before it is finished as well
            var bonus = paidBonus ?? (q.State != Done ? StreakBonus(q, gameData.GetCharacterQuestStats(q.CharacterId)) : 1.0);

            var info = new QuestInfo
            {
                Id = q.Id,
                Key = q.Key,
                Kind = q.Kind,
                Slot = q.Slot,
                Objective = q.Objective,
                Skill = q.Skill,
                Amount = q.Amount,
                Progress = q.Progress,
                State = q.State,
                RewardCoins = (long)(q.RewardCoins * bonus),
                RewardExp = Math.Round(q.RewardExp * bonus),
                RewardSkill = q.RewardSkill,
                Expires = q.Expires,
                RewardItem = GivesTome(q) ? SkillTreeManager.TomeOfForgetting : null,
            };

            if (q.Kind == Chain)
            {
                var definition = QuestChains.Get(q.Key);
                info.Step = q.Step;
                info.Steps = definition?.Steps.Length ?? 0;
                info.Target = q.Target;
                info.Options = definition != null && q.Step < definition.Steps.Length ? definition.Steps[q.Step].Options : 0;
                info.RewardTitle = q.Key;
                info.RewardDecor = DecorOf(q.Key);
                if (definition?.RewardText != null) info.RewardItem = definition.RewardText;
                var pouch = definition != null ? SeasonalTokens.ForChain(definition.Key) : 0;
                if (pouch > 0 && TokenName(definition.Event) != null)
                {
                    var text = "pouch of " + pouch + " " + TokenName(definition.Event) + "s";
                    info.RewardItem = string.IsNullOrEmpty(info.RewardItem) ? text : info.RewardItem + " and a " + text;
                }
            }
            else if (q.Kind == Seasonal && TokenName(EventOf(q)) != null)
            {
                var text = TokenName(EventOf(q));
                if (SeasonalTokens.PerSeasonalQuest > 1) text = "pouch of " + SeasonalTokens.PerSeasonalQuest + " " + text + "s"; // the game says "and a {item}"
                info.RewardItem = string.IsNullOrEmpty(info.RewardItem) ? text : info.RewardItem + " and a " + text;
            }

            // the reward skill is at the highest level: books in place of the experience (Reward gives them). The game
            // says " and a {item}", so the books join whatever else the quest gives the same way.
            var books = BooksFor(gameData.GetCharacter(q.CharacterId), q, bonus);
            if (books.Category != null)
            {
                info.RewardExp = 0;
                var text = ExperienceBooks.Describe(books.Category, books.Books);
                if (text.Length > 0) info.RewardItem = string.IsNullOrEmpty(info.RewardItem) ? text : info.RewardItem + " and a " + text;
            }
            return info;
        }

        private static string DecorOf(string chain) => VillageDecorManager.Pieces.FirstOrDefault(p => p.Quest == chain)?.Key;

        /// <summary>
        /// What a daily quest's coins and experience are multiplied by for the streak: a tenth more for each day of it,
        /// up to five days (half as much again). 1 for every other kind of quest.
        /// </summary>
        private static double StreakBonus(CharacterQuest quest, CharacterQuestStats stats) =>
            quest.Kind == Daily ? 1.0 + StreakBonusPerDay * Math.Min(StreakBonusDays, CurrentStreak(stats)) : 1.0;

        /// <summary>The streak that still counts: a day missed ends it.</summary>
        private static int CurrentStreak(CharacterQuestStats stats)
        {
            if (stats == null) return 0;
            var now = DateTime.UtcNow;
            return stats.LastDailyDay == DayOf(now) || stats.LastDailyDay == DayOf(now.AddDays(-1)) ? stats.DailyStreak : 0;
        }

        private CharacterQuestStats StatsOf(Character character)
        {
            var stats = gameData.GetCharacterQuestStats(character.Id);
            if (stats != null) return stats;
            stats = new CharacterQuestStats { Id = Guid.NewGuid(), CharacterId = character.Id };
            gameData.Add(stats);
            return stats;
        }

        /// <summary>A character of this stream's session: quests are asked for by the game the character plays in.</summary>
        private Character CharacterOf(SessionToken token, Guid characterId)
        {
            var character = gameData.GetCharacter(characterId);
            if (character == null || token == null || character.UserIdLock != token.UserId) return null;
            return character;
        }

        private static string DayOf(DateTime utc) => utc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal static string WeekOf(DateTime utc) =>
            ISOWeek.GetYear(utc).ToString(CultureInfo.InvariantCulture) + "-W" + ISOWeek.GetWeekOfYear(utc).ToString("00", CultureInfo.InvariantCulture);

        /// <summary>The same for a character and a day in every server run (string hashes change between runs).</summary>
        private static int Seed(Guid characterId, string period)
        {
            var hash = characterId.GetHashCode();
            foreach (var c in period) hash = hash * 31 + c;
            return hash;
        }
    }
}
