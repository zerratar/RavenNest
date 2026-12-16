using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Extensions;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.BusinessLogic.Game
{
    public class GameManager
    {
        private readonly ILogger<GameManager> logger;
        private readonly IServerManager serverManager;
        private readonly SessionManager sessionManager;
        private readonly PlayerInventoryProvider inventoryProvider;
        private readonly GameData gameData;
        private readonly LegendaryManager legendaries;
        private readonly SubstitutionManager substitutions;

        private readonly Guid expScrollId;
        private readonly Guid dungeonScrollId;
        private readonly Guid raidScrollId;
        private readonly Guid ferryScrollId;

        public GameManager(
            ILogger<GameManager> logger,
            IServerManager serverManager,
            SessionManager sessionManager,
            PlayerInventoryProvider inventoryProvider,
            GameData gameData,
            LegendaryManager legendaries,
            SubstitutionManager substitutions)
        {
            this.logger = logger;
            this.serverManager = serverManager;
            this.sessionManager = sessionManager;
            this.inventoryProvider = inventoryProvider;
            this.gameData = gameData;
            this.legendaries = legendaries;
            this.substitutions = substitutions;

            var items = gameData.GetKnownItems();

            this.raidScrollId = items.RaidScroll.Id;
            this.dungeonScrollId = items.DungeonScroll.Id;
            this.expScrollId = items.ExpMultiplierScroll.Id;
            this.ferryScrollId = items.FerryScroll.Id;
        }

        public GameInfo GetGameInfo(SessionToken session)
        {
            return null;
        }

        public UseExpScrollResult UseExpScroll(SessionToken sessionToken, Guid characterId, int count)
        {
            if (count <= 0)
                return UseExpScrollResult.Error(sessionManager.GetExpMultiplier());

            var session = gameData.GetSession(sessionToken.SessionId);
            if (session == null)
                return UseExpScrollResult.Error(sessionManager.GetExpMultiplier());

            var character = gameData.GetCharacter(characterId);
            var inventory = inventoryProvider.Get(characterId);

            DataModels.UserBankItem bankItemScroll = null;

            var scrolls = inventory.GetUnequippedItems(DataModels.ItemCategory.Scroll);
            var scroll = scrolls.FirstOrDefault(x => x.Item.Name.Contains("exp", StringComparison.OrdinalIgnoreCase));
            if (scroll.IsNull() || scroll.Amount <= 0)
            {
                var bankItems = gameData.GetUserBankItems(character.UserId);
                bankItemScroll = bankItems.FirstOrDefault(x => IsScrollOfType(x, ScrollType.Experience));
                if (bankItemScroll == null)
                {
                    return UseExpScrollResult.InsufficientScrolls(sessionManager.GetExpMultiplier());
                }
            }

            int left = serverManager.GetIncreasableGlobalExpAmount();
            int usageCount = count;

            if (bankItemScroll != null)
            {
                usageCount = (int)bankItemScroll.Amount;
            }
            else
            {
                usageCount = (int)scroll.Amount;
            }

            usageCount = (int)Math.Min(count, Math.Min(usageCount, left));
            if (left <= 0 || usageCount <= 0)
            {
                return UseExpScrollResult.Success(0, sessionManager.GetExpMultiplier());
            }

            var user = gameData.GetUser(character.UserId);
            if (serverManager.IncreaseGlobalExpMultiplier(user, usageCount))
            {
                if (bankItemScroll != null)
                {
                    gameData.RemoveFromStash(bankItemScroll, usageCount);
                }
                else
                {
                    inventory.RemoveItem(scroll, usageCount);
                }

                return UseExpScrollResult.Success(usageCount, sessionManager.GetExpMultiplier());
            }

            return UseExpScrollResult.Success(0, sessionManager.GetExpMultiplier());
        }

        /// <summary>
        ///     A Tower Boss Scroll found after a won tower boss fight (RavenNest.Combat.TowerRepeat.ScrollChance): one
        ///     roll for the fight, whatever the crowd, and one of those who fought finds it. It was a roll for each
        ///     character; since a scroll calls back every beaten boss, a crowd of thirty then found about one a fight
        ///     and the bosses' waits never applied to a big stream (the owner, 2026-12-01).
        /// </summary>
        public EventItemReward[] RollTowerScrolls(DataModels.GameSession gameSession, Guid[] characters, double chance)
        {
            var rewards = new List<EventItemReward>();
            var scroll = gameData.GetKnownItems().TowerBossScroll;
            if (gameSession == null || characters == null || scroll == null) return rewards.ToArray();
            if (Random.Shared.NextDouble() >= chance) return rewards.ToArray();
            var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
            var fought = characters.Distinct().Select(id => sessionCharacters.FirstOrDefault(x => x.Id == id)).Where(x => x != null).ToList();
            if (fought.Count == 0) return rewards.ToArray();
            var finder = fought[Random.Shared.Next(fought.Count)];
            var stack = inventoryProvider.Get(finder.Id).AddItem(scroll.Id, 1).FirstOrDefault();
            if (stack != null) rewards.Add(new EventItemReward { Amount = 1, CharacterId = finder.Id, ItemId = scroll.Id, InventoryItemId = stack.Id });
            return rewards.ToArray();
        }

        /// <summary>Takes one Tower Boss Scroll from the character, its backpack first, then its owner's stash. False when it has none.</summary>
        public bool TakeTowerBossScroll(DataModels.Character character)
        {
            var scroll = gameData.GetKnownItems().TowerBossScroll;
            if (character == null || scroll == null) return false;
            var inventory = inventoryProvider.Get(character.Id);
            var stack = inventory.GetUnequippedItems(DataModels.ItemCategory.Scroll).FirstOrDefault(x => x.ItemId == scroll.Id && x.Amount > 0);
            if (!stack.IsNull()) return inventory.RemoveItem(stack, 1);
            var stashed = gameData.GetUserBankItems(character.UserId).FirstOrDefault(x => x.ItemId == scroll.Id && x.Amount > 0);
            return stashed != null && gameData.RemoveFromStash(stashed, 1);
        }

        public ScrollUseResult UseScroll(SessionToken sessionToken, Guid characterId, ScrollType scrollType)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session == null)
                return ScrollUseResult.Error;

            var character = gameData.GetCharacter(characterId);
            //if (session.UserId != character.UserIdLock)
            //    return ScrollUseResult.Error;

            var inventory = inventoryProvider.Get(characterId);
            var scrolls = inventory.GetUnequippedItems(DataModels.ItemCategory.Scroll);


            DataModels.UserBankItem bankItemScroll = null;
            var scroll = scrolls.FirstOrDefault(x => IsScrollOfType(x, scrollType));
            if (scroll.IsNull())
            {
                var bankItems = gameData.GetUserBankItems(character.UserId);
                bankItemScroll = bankItems.FirstOrDefault(x => IsScrollOfType(x, scrollType));
                if (bankItemScroll == null)
                {
                    return ScrollUseResult.InsufficientScrolls;
                }
            }
            var result = ScrollUseResult.Error;
            var isExpScroll = scrollType == ScrollType.Experience;//scroll.Item.Name.Contains("exp", StringComparison.OrdinalIgnoreCase);
            if (isExpScroll)
            {
                if (!serverManager.CanIncreaseGlobalExpMultiplier())
                    return ScrollUseResult.Error;

                var user = gameData.GetUser(character.UserId);
                if (serverManager.IncreaseGlobalExpMultiplier(user))
                {
                    if (bankItemScroll != null)
                    {
                        // Remove Scroll from Stash
                        gameData.RemoveFromStash(bankItemScroll, 1);
                    }
                    else
                    {
                        inventory.RemoveItem(scroll, 1);
                    }

                    return ScrollUseResult.Success;
                }
            }
            else
            {
                if (bankItemScroll != null)
                {
                    // Remove Scroll from Stash
                    if (gameData.RemoveFromStash(bankItemScroll, 1))
                    {
                        return ScrollUseResult.Success;
                    }
                }
                else
                {
                    if (inventory.RemoveItem(scroll, 1))
                    {
                        return ScrollUseResult.Success;
                    }
                }
            }

            return ScrollUseResult.Error;
        }

        private bool IsScrollOfType(DataModels.UserBankItem item, ScrollType scrollType)
        {
            if (scrollType == ScrollType.Experience)
            {
                return item.ItemId == expScrollId;
            }

            if (scrollType == ScrollType.Raid)
            {
                return item.ItemId == raidScrollId;
            }

            if (scrollType == ScrollType.Ferry)
            {
                return item.ItemId == ferryScrollId;
            }

            return item.ItemId == dungeonScrollId;
        }

        private static bool IsScrollOfType(ReadOnlyInventoryItem item, ScrollType scrollType)
        {
            return item.Item.Name.Contains(scrollType == ScrollType.Experience ? "exp" : scrollType.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public EventCollection GetGameEvents(SessionToken session)
        {
            var gameSession = gameData.GetSession(session.SessionId);
            if (gameSession == null)
            {
                return new EventCollection();
            }

            var events = gameData.GetSessionEvents(gameSession).AsList();
            if (events == null || events.Count == 0)
                events = gameData.GetUserEvents(gameSession.UserId).AsList();

            var eventCollection = new EventCollection();

            foreach (var ev in events)
            {
                var gameEvent = ModelMapper.Map(ev);
                if (eventCollection.Revision < gameEvent.Revision)
                    eventCollection.Revision = gameEvent.Revision;

                //if (gameEvent.Revision > gameSession.Revision)
                eventCollection.Add(gameEvent);
                gameData.Remove(ev);
            }

            //if (eventCollection.Revision > gameSession.Revision)
            //{
            //    gameSession.Revision = eventCollection.Revision;
            //}

            return eventCollection;
        }

        public ScrollInfoCollection GetScrolls(SessionToken session, Guid characterId)
        {
            var gameSession = gameData.GetSession(session.SessionId);
            if (gameSession == null)
            {
                return new ScrollInfoCollection();
            }

            var inventory = inventoryProvider.Get(characterId);
            if (inventory == null)
            {
                return new ScrollInfoCollection();
            }

            var scrolls = inventory.GetUnequippedItems(DataModels.ItemCategory.Scroll);
            if (scrolls.Count == 0)
            {
                return new ScrollInfoCollection();
            }

            return new ScrollInfoCollection(scrolls.Select(x => new ScrollInfo(x.ItemId, x.Item?.Name, x.Amount)));
        }

        public bool ClearPlayers(SessionToken session)
        {
            var gameSession = gameData.GetSession(session.SessionId);
            if (gameSession == null)
            {
                return false;
            }

            var characters = gameData.GetCharactersByUserLock(gameSession.UserId);
            foreach (var c in characters)
            {
                if (c.UserIdLock != null)
                    c.PrevUserIdLock = c.UserIdLock;
                c.UserIdLock = null;
            }

            return true;
        }

        public IReadOnlyList<ItemDrop> GetDungeonDropList(int tier)
        {
            /*  DungeonTier
                Common = 0,
                Uncommon = 1,
                Rare = 2,
                Epic = 3,
                Legendary = 4,
                Dynamic = 5
             */

            return gameData.GetItemDrops().Where(x => CanBeDropped(x, tier)).OrderBy(x => System.Random.Shared.Next()).ToList();
        }

        public IReadOnlyList<ItemDrop> GetRaidDropList()
        {
            return gameData.GetItemDrops().Where(x => CanBeDropped(x)).OrderBy(x => System.Random.Shared.Next()).ToList();
        }

        public bool CanBeDropped(ItemDrop itemDrop, int tier = 0)
        {
            if (itemDrop == null) return false;
            if (gameData.GetItem(itemDrop.ItemId) == null)
                return false;

            if (itemDrop.Tier > tier) return false;
            if (itemDrop.DropStartMonth == null || itemDrop.DropStartMonth == 0 || itemDrop.DropDurationMonths == null || itemDrop.DropDurationMonths == 0)
                return true; // no date restriction

            var now = DateTime.UtcNow;
            var startMonth = itemDrop.DropStartMonth.Value;
            var start = new DateTime(now.Year, startMonth, 1);
            var end = start.AddMonths(itemDrop.DropDurationMonths.Value);
            if (now >= start && now <= end) return true;

            // December's drops (Christmas Tokens, Santa Hats) last as long as the winter festival, which runs to January 6
            // (RavenNest.Combat.Seasons, the game's docs/winter-festival-design.md); a month only reaches January 1.
            return startMonth == 12 && RavenNest.Combat.Seasons.IsRunning(RavenNest.Combat.Seasons.Christmas, now);
        }

        /// <summary>How many of the characters the game rewarded are really in the session.</summary>
        private static int CountParticipants(IEnumerable<DataModels.Character> sessionCharacters, Guid[] characters)
        {
            if (characters == null || sessionCharacters == null) return 0;
            var count = 0;
            foreach (var c in characters.Distinct())
            {
                if (sessionCharacters.Any(x => x.Id == c)) count++;
            }

            return count;
        }

        /// <summary>
        /// Pays the session owner's village for a defeated raid or dungeon, on top of the players' rewards
        /// (see VillageCoinRewards).
        /// </summary>
        private void PayVillage(DataModels.GameSession gameSession, int coins)
        {
            if (coins <= 0) return;
            try
            {
                var village = gameData.GetOrCreateVillageBySession(gameSession);
                if (village == null) return;
                var resources = gameData.GetResources(village.ResourcesId);
                if (resources == null) return;
                resources.Coins += coins;
            }
            catch (Exception exc)
            {
                logger.LogError("Could not pay the village for a raid or dungeon: " + exc);
            }
        }

        /// <summary>
        ///     A character's loot luck: from its skill tree (the build is kept parsed), and from the bonds that are awake
        ///     among what it wears (the Honest Edge of the Golden and Silver Axes; RavenNest.Combat.Bonds).
        /// </summary>
        private double LootLuckOf(Guid characterId)
        {
            var luck = RavenNest.Combat.LootLuck.Of(SkillTreeManager.BuildOf(gameData, characterId));
            try
            {
                var inventory = inventoryProvider.Get(characterId);
                if (inventory != null)
                {
                    var worn = new HashSet<Guid>(inventory.GetEquippedItems().Select(x => x.ItemId));
                    luck += RavenNest.Combat.Bonds.LootLuck(worn);
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Loot luck: the worn bonds of " + characterId + " could not be read: " + exc.Message);
            }
            return luck;
        }

        private ConcurrentDictionary<Guid, DateTime> lastDungeonReward = new ConcurrentDictionary<Guid, DateTime>();
        private ConcurrentDictionary<Guid, DateTime> lastRaidReward = new ConcurrentDictionary<Guid, DateTime>();
        /// <param name="asRaid">A won break, paid as a gate: it counts as a won raid for quests and achievements, not as a
        /// cleared dungeon ("Win a break" and the Strange doors chain never moved, 2026-12-03).</param>
        public EventItemReward[] GetDungeonRewardsAsync(SessionToken session, int tier, Guid[] characters, bool asRaid = false)
        {
            try
            {
                if (lastDungeonReward.TryGetValue(session.SessionId, out var dateTime))
                {
                    if (DateTime.UtcNow - dateTime <= TimeSpan.FromSeconds(5))
                    {
                        return new EventItemReward[0];
                    }
                }
                var gameSession = gameData.GetSession(session.SessionId);
                if (gameSession == null) return null;
                var rewards = new List<EventItemReward>();
                var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
                var rng = Random.Shared;
                var dropList = GetDungeonDropList(tier);

                var knownItems = gameData.GetKnownItems();

                var now = DateTime.UtcNow;
                var seasonalTokenDropRate = SeasonalTokens.Roll(now);

                // everyone the server rewards for it finished it: one dungeon (or a break's raid) for the stream, every one of them a helper
                var finished = characters.Select(c => sessionCharacters.FirstOrDefault(x => x.Id == c)).Where(x => x != null).Distinct().ToList();
                if (asRaid) QuestTracker.RaidWon(finished);
                else QuestTracker.DungeonCleared(finished);

                foreach (var c in characters)
                {
                    var character = sessionCharacters.FirstOrDefault(x => x.Id == c);
                    if (character == null) continue;
                    RollEgg(RavenNest.Combat.EggSource.Dungeon, tier, character, rewards, rng);

                    var value = rng.NextDouble();
                    var dropChance = value >= 0.5 ? 1f : 0.80f;
                    var skills = gameData.GetCharacterSkills(character.SkillsId);

                    var dl = dropList.Where(x => x != null && x.SlayerLevelRequirement <= skills.SlayerLevel).ToList();
                    if (dl.Count == 0) continue;

                    //dropList.OrderByRandomWeighted(x => GetDropRate(x, skills))

                    var tokenDrop = dl.FirstOrDefault(x => x.ItemId == knownItems.HalloweenToken.Id || x.ItemId == knownItems.ChristmasToken.Id);
                    if (tokenDrop != null)
                    {
                        if (rng.NextDouble() <= seasonalTokenDropRate)
                        {
                            var inv = inventoryProvider.Get(character.Id);
                            var stack = inv.AddItem(tokenDrop.ItemId, 1).FirstOrDefault();

                            // log when a seasonal token is dropped so I can keep track on this.

                            logger.LogError("Token Drop from Dungeon from " + (Math.Round(seasonalTokenDropRate * 100)) + "%, Player: " + character.Name);

                            rewards.Add(new EventItemReward
                            {
                                Amount = 1,
                                CharacterId = character.Id,
                                ItemId = tokenDrop.ItemId,
                                InventoryItemId = stack.Id
                            });
                            if (!SeasonalTokens.IsBoosted(now)) continue; // boosted tokens come on top of the loot
                        }
                    }

                    // pick an item at random based on highest drop rate
                    var dropRates = dl.Select((x, index) => new { Name = gameData.GetItem(x.ItemId).Name, DropRate = GetDropRate(x, index, dropList.Count, 0, skills), ItemId = x.ItemId }).ToArray();

                    // loot luck (Treasure Hunter, Legend of the Hunt, Fortune's Favorite): that share more items, so
                    // where the item is already sure, a chance of a second one
                    var items = RavenNest.Combat.LootLuck.Items(dropChance, LootLuckOf(character.Id), rng.NextDouble(), rng.NextDouble());
                    for (var n = 0; n < items; ++n)
                    {
                        var item = dropRates.Weighted(x => x.DropRate, rng);
                        // heroic dungeons sometimes give two tokens. Until 2026-12-16 only one was added and two were
                        // told (QuestManager.GiveMissingSecondTokens gives those back; it reads the old "Token Drop from
                        // Dungeon: " lines, so this one is worded differently)
                        var amount = 1;
                        if (item.Name.Contains("token", StringComparison.OrdinalIgnoreCase))
                        {
                            amount = tier > 0 && rng.NextDouble() >= 0.5 ? 2 : 1;
                            logger.LogError("Token Drop from Dungeon loot: " + item.Name + ", Player: " + character.Name + ", Amount: " + amount);
                        }

                        var inv = inventoryProvider.Get(character.Id);
                        var stack = inv.AddItem(item.ItemId, amount).FirstOrDefault();

                        rewards.Add(new EventItemReward
                        {
                            Amount = amount,
                            CharacterId = character.Id,
                            ItemId = item.ItemId,
                            InventoryItemId = stack.Id
                        });
                    }
                }

                // the Legendaries (docs/legendary-design.md): every boss awakens the worn ones; a heroic dungeon's may find one
                rewards.AddRange(legendaries.BossFell(gameSession, characters, RavenNest.Combat.Legendary.DungeonCounts(tier) ? RavenNest.Combat.LegendarySource.Dungeon : (RavenNest.Combat.LegendarySource?)null));
                // Substitution's rare finds (docs/substitution-escape-idea.md): a Legendary dungeon's boss
                if (RavenNest.Combat.Substitution.DungeonCounts(tier))
                    rewards.AddRange(substitutions.BossFell(gameSession, characters, RavenNest.Combat.SubstitutionSource.DungeonBoss));

                PayVillage(gameSession, VillageCoinRewards.ForDungeon(tier, CountParticipants(sessionCharacters, characters)));
                return rewards.ToArray();
            }
            finally
            {
                lastDungeonReward[session.SessionId] = DateTime.UtcNow;
            }
        }

        private ConcurrentDictionary<Guid, DateTime> lastHeroChest = new ConcurrentDictionary<Guid, DateTime>();
        private static readonly TimeSpan HeroChestEvery = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Hero mode's reward chest (the game's WaveRun, docs/hero-mode-design.md 7d): after a run of at least five
        /// waves, items from the dungeon drop table, its tier from the waves (5 common, 10 uncommon, 15 rare, 25 epic,
        /// 40 legendary). The first character is the hero, who gets one item plus one for every ten waves (five at
        /// most); the others (the top helpers) one each. Not a dungeon: no dungeon quest progress. Once every ten
        /// minutes per session: once a minute let "hold five waves, fall, again" open a chest every four minutes.
        /// </summary>
        public EventItemReward[] GetHeroChest(SessionToken session, int waves, Guid[] characters)
        {
            if (waves < 5 || characters == null || characters.Length == 0) return new EventItemReward[0];
            if (lastHeroChest.TryGetValue(session.SessionId, out var last) && DateTime.UtcNow - last <= HeroChestEvery) return new EventItemReward[0];
            var gameSession = gameData.GetSession(session.SessionId);
            if (gameSession == null) return null;
            lastHeroChest[session.SessionId] = DateTime.UtcNow;

            var tier = waves >= 40 ? 4 : waves >= 25 ? 3 : waves >= 15 ? 2 : waves >= 10 ? 1 : 0;
            var rewards = new List<EventItemReward>();
            var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
            var rng = Random.Shared;
            var dropList = GetDungeonDropList(tier);
            for (var i = 0; i < characters.Length && i < 4; ++i)
            {
                var character = sessionCharacters.FirstOrDefault(x => x.Id == characters[i]);
                if (character == null) continue;
                var skills = gameData.GetCharacterSkills(character.SkillsId);
                var dl = dropList.Where(x => x != null && x.SlayerLevelRequirement <= skills.SlayerLevel).ToList();
                if (dl.Count == 0) continue;
                var rolls = i == 0 ? Math.Min(5, 1 + waves / 10) : 1;
                for (var r = 0; r < rolls; ++r)
                {
                    var dropRates = dl.Select((x, index) => new { DropRate = GetDropRate(x, index, dropList.Count, 0, skills), ItemId = x.ItemId }).ToArray();
                    var item = dropRates.Weighted(x => x.DropRate, rng);
                    var stack = inventoryProvider.Get(character.Id).AddItem(item.ItemId, 1).FirstOrDefault();
                    rewards.Add(new EventItemReward { Amount = 1, CharacterId = character.Id, ItemId = item.ItemId, InventoryItemId = stack.Id });
                }
            }
            return rewards.ToArray();
        }

        /// <summary>
        /// A tower floor's chest (the game's docs/tower-design.md): for every character, <paramref name="rolls"/> items from
        /// the dungeon drop table of <paramref name="tier"/>, the ones their Slayer level allows. No throttle and no quest
        /// progress here: the tower's manager decides when a floor pays.
        /// </summary>
        /// <param name="chance">Each character's chance of the chest at all (a repeat kill's is RavenNest.Combat.TowerRepeat.ChestChance).</param>
        public EventItemReward[] RollTowerChest(DataModels.GameSession gameSession, int tier, Guid[] characters, int rolls, double chance = 1)
        {
            var rewards = new List<EventItemReward>();
            if (gameSession == null || characters == null) return rewards.ToArray();
            var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
            var rng = Random.Shared;
            var dropList = GetDungeonDropList(Math.Clamp(tier, 0, 4));
            foreach (var id in characters.Distinct())
            {
                var character = sessionCharacters.FirstOrDefault(x => x.Id == id);
                if (character == null) continue;
                if (chance < 1 && rng.NextDouble() >= chance) continue;
                RollEgg(RavenNest.Combat.EggSource.Tower, Math.Clamp(tier, 0, 4), character, rewards, rng);
                var skills = gameData.GetCharacterSkills(character.SkillsId);
                var dl = dropList.Where(x => x != null && x.SlayerLevelRequirement <= skills.SlayerLevel).ToList();
                if (dl.Count == 0) continue;
                for (var r = 0; r < rolls; ++r)
                {
                    var dropRates = dl.Select((x, index) => new { DropRate = GetDropRate(x, index, dropList.Count, 0, skills), ItemId = x.ItemId }).ToArray();
                    var item = dropRates.Weighted(x => x.DropRate, rng);
                    var stack = inventoryProvider.Get(character.Id).AddItem(item.ItemId, 1).FirstOrDefault();
                    rewards.Add(new EventItemReward { Amount = 1, CharacterId = character.Id, ItemId = item.ItemId, InventoryItemId = stack.Id });
                }
            }
            return rewards.ToArray();
        }

        /// <summary>
        ///     Class gear from a tower clear's chest (the game's docs/class-gear-design.md, "From the tower"): for every
        ///     character the chance of RavenNest.Combat.TowerLoot, then one piece of a line that fits what the character
        ///     trains (the lines auto-equip counts as fitting; the lines it wears when the skill names none; any line when
        ///     that names none either), of the highest tier at or below the floor's level that the character can wear,
        ///     with a gem of the floor's band in its first socket when the piece has sockets. The gem is an ordinary one:
        ///     it can be taken out or socketed over with the usual chance to keep it.
        ///     Every line that has pieces is in it (ItemLines and GameData.ClassGear's table, no list of lines here).
        /// </summary>
        public EventItemReward[] RollTowerGear(DataModels.GameSession gameSession, int floor, Guid[] characters, bool firstClearByStream)
        {
            var rewards = new List<EventItemReward>();
            if (gameSession == null || characters == null) return rewards.ToArray();
            var made = GameData.ClassGearLinesMade;
            if (made.Count == 0) return rewards.ToArray();
            var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
            var rng = Random.Shared;
            var floorTier = RavenNest.Combat.TowerLoot.GearTier(ItemLines.TierLevels, floor);
            foreach (var id in characters.Distinct())
            {
                try
                {
                    var character = sessionCharacters.FirstOrDefault(x => x.Id == id);
                    if (character == null) continue;
                    if (!RavenNest.Combat.TowerLoot.Drops(firstClearByStream, rng.NextDouble())) continue;
                    var skills = gameData.GetCharacterSkills(character.SkillsId);
                    if (skills == null) continue;
                    var inventory = inventoryProvider.Get(character.Id);

                    // the lines that fit: by the trained skill, else by what is worn, else every line
                    var state = gameData.GetCharacterState(character.StateId);
                    var fits = GearScore.FitsFor(state?.Task, state?.TaskArgument);
                    if (fits == 0)
                    {
                        foreach (var worn in inventory.GetEquippedItems())
                        {
                            if (worn.Item != null) fits = fits | GearScore.KeepWorn(0, (RavenNest.Models.ItemMaterial)worn.Item.Material);
                        }
                    }
                    // the Taming line only comes this way: to a fighter with a battle pet out, now and then, in place of
                    // their skill's line (TowerLoot.BeastmasterChance); never as "any line"
                    var lines = made.Where(l => ItemLines.Has(fits, l)).ToList();
                    if (lines.Count == 0) lines = made.Where(l => l != ItemLine.Beastmaster).ToList();
                    var line = lines[RavenNest.Combat.TowerLoot.Pick(lines.Count, rng.NextDouble())];
                    var pet = gameData.GetActivePet(character.Id);
                    var petOut = pet != null && !string.IsNullOrEmpty(pet.Species) && !BattlePetManager.ItemGone(gameData, pet);
                    if (made.Contains(ItemLine.Beastmaster) && RavenNest.Combat.TowerLoot.Beastmaster(petOut, rng.NextDouble()))
                        line = ItemLine.Beastmaster;

                    // one of the five slots (the head's two looks count as one), then down from the floor's tier
                    // to the first the character can wear
                    var slotCount = GameData.ClassGearSlots(line, 1).Count;
                    if (slotCount == 0) continue;
                    var slot = RavenNest.Combat.TowerLoot.Pick(slotCount, rng.NextDouble());
                    var look = rng.NextDouble();
                    DataModels.Item item = null;
                    for (var tier = floorTier; tier >= 1 && item == null; --tier)
                    {
                        var ids = GameData.ClassGearSlots(line, tier)[slot];
                        var candidate = gameData.GetItem(ids[RavenNest.Combat.TowerLoot.Pick(ids.Length, look)]);
                        if (candidate != null && PlayerInventory.CanEquipItem(candidate, skills)) item = candidate;
                    }
                    if (item == null) continue;

                    // the gem in its first socket: the band's element, at a tier that grows with the floor
                    string sockets = null;
                    if (GemManager.TryGetSlot(item, out var gemSlot))
                    {
                        var kind = RavenNest.Combat.TowerLoot.Gem(floor, ItemLines.ArmorFactor(line));
                        var gemTier = RavenNest.Combat.TowerLoot.GemTier(floor);
                        if (gameData.GetItem(RavenNest.Combat.Gems.ItemId(kind, gemTier)) != null)
                            sockets = RavenNest.Combat.TowerLoot.Sockets(kind, gemTier, RavenNest.Combat.Gems.Sockets(GameMath.GetItemLevel(item), gemSlot, (int)item.Type));
                    }

                    var stack = inventory.AddItem(item.Id, 1, sockets: sockets).FirstOrDefault();
                    if (stack == null) continue;
                    rewards.Add(new EventItemReward { Amount = 1, CharacterId = character.Id, ItemId = item.Id, InventoryItemId = stack.Id, Sockets = sockets });
                }
                catch (Exception exc)
                {
                    logger.LogError("Could not give class gear from the tower: " + exc);
                }
            }
            return rewards.ToArray();
        }

        /// <summary>
        ///     A tower boss fell (TowerManager): the worn Legendaries awaken, and a boss of the top band may give one. A
        ///     repeat kill (<paramref name="rare"/> false) still awakens them but finds nothing rare: the rare finds are
        ///     tuned for each boss falling once, so only one repeat kill in four rolls for them (TowerRepeat.RareShare).
        /// </summary>
        public EventItemReward[] TowerBossFell(DataModels.GameSession gameSession, int floor, Guid[] characters, bool rare = true)
        {
            var rewards = legendaries.BossFell(gameSession, characters, rare && RavenNest.Combat.Legendary.TowerCounts(floor) ? RavenNest.Combat.LegendarySource.Tower : (RavenNest.Combat.LegendarySource?)null);
            // Substitution's rare finds (docs/substitution-escape-idea.md): the chests from floor 2 up and every floor boss,
            // the piece at or below the part's synced level
            var source = rare ? RavenNest.Combat.Substitution.TowerSource(floor) : null;
            if (source == null) return rewards;
            var found = substitutions.BossFell(gameSession, characters, source.Value, RavenNest.Combat.Tower.SyncLevel(floor));
            return found.Length == 0 ? rewards : rewards.Concat(found).ToArray();
        }

        /// <summary>
        ///     A tower boss's trophies (RavenNest.Combat.TowerBoss.Trophies, the game's docs/dark-fortress-design.md): on
        ///     the stream's first clear of the floor, each character who fought has RavenNest.Combat.TowerLoot's chance of
        ///     one of them, picked at random. The trophies are named Dark Fortress pieces (GameData.DarkFortress).
        /// </summary>
        public EventItemReward[] RollTowerTrophies(DataModels.GameSession gameSession, int floor, Guid[] characters, bool firstClearByStream)
        {
            var rewards = new List<EventItemReward>();
            var boss = RavenNest.Combat.Tower.Get(floor)?.Boss;
            if (gameSession == null || characters == null || boss == null || boss.Trophies == null || boss.Trophies.Length == 0) return rewards.ToArray();
            var trophies = boss.Trophies.Select(GameData.DarkFortressItemByName).Where(x => x != null && gameData.GetItem(x.Value) != null).Select(x => x.Value).ToArray();
            if (trophies.Length == 0) return rewards.ToArray();
            var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
            var rng = Random.Shared;
            foreach (var id in characters.Distinct())
            {
                try
                {
                    var character = sessionCharacters.FirstOrDefault(x => x.Id == id);
                    if (character == null) continue;
                    if (!RavenNest.Combat.TowerLoot.Trophy(firstClearByStream, rng.NextDouble())) continue;
                    var itemId = trophies[RavenNest.Combat.TowerLoot.Pick(trophies.Length, rng.NextDouble())];
                    var stack = inventoryProvider.Get(character.Id).AddItem(itemId, 1).FirstOrDefault();
                    if (stack == null) continue;
                    rewards.Add(new EventItemReward { Amount = 1, CharacterId = character.Id, ItemId = itemId, InventoryItemId = stack.Id });
                }
                catch (Exception exc)
                {
                    logger.LogError("Could not give a tower trophy: " + exc);
                }
            }
            return rewards.ToArray();
        }

        /// <summary>
        ///     A pet egg now and then (RavenNest.Combat.PetEggs): the source's chance per character, then an egg from its
        ///     table at the tier. Added to the inventory and to the rewards the game shows.
        /// </summary>
        private void RollEgg(RavenNest.Combat.EggSource source, int tier, DataModels.Character character, List<EventItemReward> rewards, Random rng)
        {
            try
            {
                if (rng.NextDouble() >= RavenNest.Combat.PetEggs.Chance(source, tier)) return;
                var species = RavenNest.Combat.PetEggs.Pick(source, tier, rng.NextDouble());
                if (species == null) return;
                var itemId = RavenNest.Combat.PetEggs.ItemId(species.Id);
                if (gameData.GetItem(itemId) == null) return;
                var stack = inventoryProvider.Get(character.Id).AddItem(itemId, 1).FirstOrDefault();
                rewards.Add(new EventItemReward { Amount = 1, CharacterId = character.Id, ItemId = itemId, InventoryItemId = stack.Id });
            }
            catch (Exception exc)
            {
                logger.LogError("Could not give a pet egg: " + exc);
            }
        }

        public EventItemReward[] GetRaidRewardsAsync(SessionToken session, Guid[] characters)
        {
            try
            {
                if (lastRaidReward.TryGetValue(session.SessionId, out var dateTime))
                {
                    if (DateTime.UtcNow - dateTime <= TimeSpan.FromSeconds(5))
                    {
                        return new EventItemReward[0];
                    }
                }

                var gameSession = gameData.GetSession(session.SessionId);
                if (gameSession == null) return null;
                var rewards = new List<EventItemReward>();
                var sessionCharacters = gameData.GetActiveSessionCharacters(gameSession);
                var rng = Random.Shared;

                var knownItems = gameData.GetKnownItems();

                var dropList = GetRaidDropList();
                var dropChance = 0.5;

                var now = DateTime.UtcNow;
                var seasonalTokenDropRate = SeasonalTokens.Roll(now);

                // everyone the server rewards for it finished it: one raid for the stream, every one of them a helper
                QuestTracker.RaidWon(characters.Select(c => sessionCharacters.FirstOrDefault(x => x.Id == c)).Where(x => x != null).Distinct().ToList());

                foreach (var c in characters)
                {
                    var character = sessionCharacters.FirstOrDefault(x => x.Id == c);
                    if (character == null) continue;
                    RollEgg(RavenNest.Combat.EggSource.Raid, 0, character, rewards, rng);

                    var skills = gameData.GetCharacterSkills(character.SkillsId);

                    var dl = dropList.Where(x => x != null && x.SlayerLevelRequirement <= skills.SlayerLevel).ToList();
                    if (dl.Count == 0) continue;

                    // check if we have a token drop
                    // then flip a coin to see if we should get a token or just select a random item

                    var tokenDrop = dl.FirstOrDefault(x => x.ItemId == knownItems.HalloweenToken.Id || x.ItemId == knownItems.ChristmasToken.Id);
                    if (tokenDrop != null)
                    {
                        if (rng.NextDouble() <= seasonalTokenDropRate)
                        {
                            var inv = inventoryProvider.Get(character.Id);
                            var stack = inv.AddItem(tokenDrop.ItemId, 1).FirstOrDefault();

                            // log when a seasonal token is dropped so I can keep track on this.

                            logger.LogError("Token Drop from Raid from " + (Math.Round(seasonalTokenDropRate * 100)) + "%, Player: " + character.Name);

                            rewards.Add(new EventItemReward
                            {
                                Amount = 1,
                                CharacterId = character.Id,
                                ItemId = tokenDrop.ItemId,
                                InventoryItemId = stack.Id
                            });
                            if (!SeasonalTokens.IsBoosted(now)) continue; // boosted tokens come on top of the loot
                        }
                    }

                    // pick an item at random based on highest drop rate

                    var dropRates = dl.Select((x, index) => new { Name = gameData.GetItem(x.ItemId).Name, DropRate = GetDropRate(x, index, dropList.Count, 0, skills), ItemId = x.ItemId }).ToArray();

                    // loot luck: that share more items (LootLuck)
                    var items = RavenNest.Combat.LootLuck.Items(dropChance, LootLuckOf(character.Id), rng.NextDouble(), rng.NextDouble());
                    for (var n = 0; n < items; ++n)
                    {
                        var item = dropRates.Weighted(x => x.DropRate, rng);

                        var inv = inventoryProvider.Get(character.Id);
                        var stack = inv.AddItem(item.ItemId, 1).FirstOrDefault();

                        // log when a seasonal token is dropped so I can keep track on this.

                        if (item.Name.Contains("token", StringComparison.OrdinalIgnoreCase))
                        {
                            logger.LogError("Token Drop from Raid: " + item.Name + ", Player: " + character.Name);
                        }

                        rewards.Add(new EventItemReward
                        {
                            Amount = 1,
                            CharacterId = character.Id,
                            ItemId = item.ItemId,
                            InventoryItemId = stack.Id
                        });
                    }
                }

                // the Legendaries: every raid boss awakens the worn ones and may find one
                rewards.AddRange(legendaries.BossFell(gameSession, characters, RavenNest.Combat.LegendarySource.Raid));
                // and Substitution's rare finds (docs/substitution-escape-idea.md)
                rewards.AddRange(substitutions.BossFell(gameSession, characters, RavenNest.Combat.SubstitutionSource.RaidBoss));

                PayVillage(gameSession, VillageCoinRewards.ForRaid(CountParticipants(sessionCharacters, characters)));
                return rewards.ToArray();
            }
            finally
            {
                lastRaidReward[session.SessionId] = DateTime.UtcNow;
            }
        }

        private double GetDropRate(ItemDrop drop, int index, int count, int tier, DataModels.Skills skills)
        {
            if (drop.SlayerLevelRequirement > skills.SlayerLevel) return 0;

            var item = gameData.GetItem(drop.ItemId);
            var attackScale = Math.Min(1f, skills.AttackLevel / (float)item.RequiredAttackLevel);
            var defenseScale = Math.Min(1f, skills.DefenseLevel / (float)item.RequiredDefenseLevel);
            var rangedScale = Math.Min(1f, skills.RangedLevel / (float)item.RequiredRangedLevel);
            var magicScale = Math.Min(1f, skills.MagicLevel / (float)item.RequiredMagicLevel);
            var healingScale = Math.Min(1f, Math.Max(magicScale, (skills.HealingLevel / (float)item.RequiredMagicLevel)));

            var levelRequirementFactor = Math.Clamp(attackScale * defenseScale * rangedScale * magicScale * healingScale, 0, 1.25);
            var dropChance = drop.MinDropRate;

            if (drop.DropStartMonth == null)
            {
                dropChance = drop.MaxDropRate * levelRequirementFactor;
            }
            else
            {
                var now = DateTime.UtcNow;
                var start = new DateTime(now.Year, drop.DropStartMonth.Value, 1);
                if (start > now) start = start.AddYears(-1); // early January: December's drops still run with the festival
                var end = start.AddMonths(drop.DropDurationMonths.Value);

                dropChance = (now.Date == start || now.Date >= end.AddDays(-1)
                    ? drop.MaxDropRate
                    : GameMath.Lerp(drop.MinDropRate, drop.MaxDropRate, (float)((end - now) / (end - start)))) * levelRequirementFactor;
            }

            var a = Math.Min(1d, (double)index / count);
            var b = Math.Min(1d, skills.SlayerLevel / (double)GameMath.MaxLevel);
            var rate = Math.Max(dropChance * a, dropChance * b);

            // add tier scaling

            return rate;
        }

        #region ingame action methods, commented out

        //public bool WalkTo(string userId, int x, int y, int z)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerMove,
        //        targetSession,
        //        new PlayerMove()
        //        {
        //            UserId = userId,
        //            X = x,
        //            Y = y,
        //            Z = z
        //        }
        //    ));

        //    return true;
        //}

        //public bool Attack(string userId, string targetId, AttackType attackType)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerAttack,
        //        targetSession,
        //        new PlayerAttack()
        //        {
        //            UserId = userId,
        //            TargetId = targetId,
        //            AttackType = (int)attackType,
        //        }
        //    ));

        //    return true;
        //}

        //public bool ObjectAction(string userId, string targetId, ObjectActionType actionType)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerAction,
        //        targetSession,
        //        new PlayerAction()
        //        {
        //            UserId = userId,
        //            TargetId = targetId,
        //            ActionType = (int)actionType,
        //        }
        //    ));

        //    return true;
        //}

        //public bool Join(string userId, string targetUserId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(targetUserId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    var state = gameData.GetState(character.StateId);

        //    // just push the event to the client
        //    // and make the client to try and add the player
        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerAdd,
        //        targetSession,
        //        new PlayerAdd()
        //        {
        //            UserId = userId,
        //            UserName = character.Name,
        //            Island = state?.Island,
        //            Task = state?.Task,
        //            TaskArgument = state?.TaskArgument
        //        }
        //    ));

        //    return true;
        //}

        //public bool Leave(string userId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerRemove,
        //        targetSession,
        //        new PlayerId { UserId = userId }
        //    ));

        //    return true;
        //}

        //public bool SetTask(string userId, string task, string taskArgument)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerTask,
        //        targetSession,
        //        new PlayerTask()
        //        {
        //            UserId = userId,
        //            Task = task,
        //            TaskArgument = taskArgument
        //        }
        //    ));

        //    return true;
        //}

        //public bool JoinRaid(string userId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerJoinRaid,
        //        targetSession,
        //        new PlayerId { UserId = userId }
        //    ));

        //    return true;
        //}

        //public bool JoinDungeon(string userId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerJoinDungeon,
        //        targetSession,
        //        new PlayerId { UserId = userId }
        //    ));

        //    return true;
        //}

        //public bool JoinArena(string userId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerJoinArena,
        //        targetSession,
        //        new PlayerId { UserId = userId }
        //    ));

        //    return true;
        //}

        //public bool DuelAccept(string userId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerDuelAccept,
        //        targetSession,
        //        new PlayerId { UserId = userId }
        //    ));

        //    return true;
        //}

        //public bool DuelDecline(string userId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerDuelDecline,
        //        targetSession,
        //        new PlayerId { UserId = userId }
        //    ));

        //    return true;
        //}

        //public bool DuelRequest(string userId, string targetUserId)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerDuelRequest,
        //        targetSession,
        //        new DuelRequest { UserId = userId, TargetUserId = targetUserId }
        //    ));

        //    return true;
        //}

        //public bool Travel(string userId, string island)
        //{
        //    var targetSession = gameData.GetSessionByUserId(userId);
        //    if (targetSession == null) return false;

        //    var character = gameData.GetCharacterByUserId(userId);
        //    if (character == null) return false;

        //    gameData.EnqueueGameEvent(gameData.CreateSessionEvent(
        //        GameEventType.PlayerTravel,
        //        targetSession,
        //        new PlayerTravel { UserId = userId, Island = island }
        //    ));

        //    return true;
        //}
        #endregion
    }
}
