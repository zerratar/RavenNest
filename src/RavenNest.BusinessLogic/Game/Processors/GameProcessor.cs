using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game.Processors.Tasks;
using RavenNest.BusinessLogic.Net;
using RavenNest.BusinessLogic.Twitch.Extension;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RavenNest.BusinessLogic.Game.Processors
{
    public class GameProcessor : IGameProcessor
    {
        private const string VillageProcessorName = "Village";
        private const string LoyaltyProcessorName = "loyalty";
        private const string ClanProcessorName = "Clan";
        private const string RestedProcessorName = "Rested";
        private const string QuestProcessorName = "Quest";
        private const string AchievementProcessorName = "Achievement";

        private readonly ConcurrentDictionary<string, ITaskProcessor> taskProcessors
            = new ConcurrentDictionary<string, ITaskProcessor>();

        private readonly ConcurrentDictionary<Guid, double> reportedCoinsAmount
            = new ConcurrentDictionary<Guid, double>();

        private readonly ConcurrentDictionary<Guid, DateTime> coinsReportedAt
            = new ConcurrentDictionary<Guid, DateTime>();

        /// <summary>
        ///     Coins are sent again this often even when they have not changed, so a game whose own number went wrong
        ///     is put right without waiting for the next change.
        /// </summary>
        private static readonly TimeSpan CoinsResendInterval = TimeSpan.FromSeconds(60);

        private readonly GameData gameData;
        private readonly ILogger logger;
        private readonly IRavenBotApiClient ravenbotApi;
        private readonly ITwitchExtensionConnectionProvider extensionConnectionProvider;
        private readonly ITcpSocketApiConnectionProvider tcpConnectionProvider;
        private readonly SessionManager sessionManager;
        private readonly PlayerInventoryProvider inventoryProvider;
        private readonly SessionToken sessionToken;

        private readonly DateTime activatedUtc;
        private readonly TimeSpan ExpMultiplierPushInterval = TimeSpan.FromSeconds(15);
        private readonly TimeSpan villageInfoPushInterval = TimeSpan.FromSeconds(30);
        private readonly TimeSpan pubsubPushInterval = TimeSpan.FromSeconds(30);
        private readonly TimeSpan permissionInfoPushInterval = TimeSpan.FromSeconds(10);

        private DateTime lastVillageInfoPush;
        private DateTime lastPermissionInfoPush;
        private DateTime lastExpMultiPush;
        private DateTime lastPubsubPush;
        private DateTime lastVersionUpdateSent;

        public GameProcessor(
            ILogger logger,
            IRavenBotApiClient ravenbotApi,
            ITwitchExtensionConnectionProvider extWsProvider,
            ITcpSocketApiConnectionProvider tcpConnectionProvider,
            SessionManager sessionManager,
            PlayerInventoryProvider inventoryProvider,
            GameData gameData,
            SessionToken sessionToken)
        {
            this.gameData = gameData;
            this.logger = logger;
            this.ravenbotApi = ravenbotApi;
            this.extensionConnectionProvider = extWsProvider;
            this.tcpConnectionProvider = tcpConnectionProvider;
            this.sessionManager = sessionManager;
            this.inventoryProvider = inventoryProvider;
            this.sessionToken = sessionToken;
            this.activatedUtc = DateTime.UtcNow;

            //this.questManager = new QuestManager();

            RegisterProcessor<ClanProcessor>(ClanProcessorName);
            RegisterProcessor<VillageProcessor>(VillageProcessorName);
            RegisterProcessor<LoyaltyProcessor>(LoyaltyProcessorName);
            RegisterProcessor<RestedProcessor>(RestedProcessorName);
            RegisterProcessor<QuestProcessor>(QuestProcessorName);
            RegisterProcessor<AchievementProcessor>(AchievementProcessorName);

            RegisterProcessor<FightingTaskProcessor>("Fighting");
            RegisterProcessor<MiningTaskProcessor>("Mining");
            RegisterProcessor<FishingTaskProcessor>("Fishing");
            RegisterProcessor<GatheringTaskProcessor>("Gathering");
            RegisterProcessor<AlchemyTaskProcessor>("Alchemy");
            RegisterProcessor<FarmingTaskProcessor>("Farming");
            RegisterProcessor<SailingTaskProcessor>("Sailing");
            RegisterProcessor<WoodcuttingTaskProcessor>("Woodcutting");
            RegisterProcessor<CraftingTaskProcessor>("Crafting");
            RegisterProcessor<CookingTaskProcessor>("Cooking");

            SendSessionData();

        }

        private void SendSessionData()
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session != null)
            {
                sessionManager.SendSessionSettings(session);
                sessionManager.SendVillageInfo(session);
                sessionManager.SendExpMultiplier(session);
                ravenbotApi.UpdateUserSettingsAsync(session.UserId);
            }
        }

        public void Process(CancellationTokenSource cts)
        {
            var now = DateTime.UtcNow;

            UpdateSessionTasks(now);

            PushVillageInfo(now);

            PushExpMultiplier(now);

            //PushServerTime();

            PushGameUpdated(now);

            PushPermissionDataInfo(now);

            PushGameEvents();

            PushPubSubDetailsAsync(now);
        }

        private void PushGameUpdated(DateTime now)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session == null)
            {
                return;
            }
            var updateRequiredKey = "sent_update_required";
            var state = gameData.GetSessionState(session.Id);
            if (gameData.IsExpectedVersion(state.ClientVersion))
            {
                lastVersionUpdateSent = DateTime.UnixEpoch;
                state[updateRequiredKey] = false;
                return;
            }

            var value = state.GetOrDefault<bool>(updateRequiredKey);
            if (value || (now - lastVersionUpdateSent >= TimeSpan.FromSeconds(5)))
            {
                var version = gameData.Client.ClientVersion;
                var gameEvent = gameData.CreateSessionEvent(GameEventType.GameUpdated, session, new GameUpdatedRequest
                {
                    ExpectedVersion = version,
                    UpdateRequired = GameUpdates.IsRequiredUpdate(version)
                });

                gameData.EnqueueGameEvent(gameEvent);
            }

            lastVersionUpdateSent = now;
            state[updateRequiredKey] = true;
        }

        private async Task PushPubSubDetailsAsync(DateTime utcNow)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session != null)
            {
                var user = gameData.GetUser(session.UserId);
                var elapsed = utcNow - lastPubsubPush;
                if (elapsed >= pubsubPushInterval && user != null)
                {
                    var accessToken = gameData.GetUserProperty(session.UserId, UserProperties.Twitch_PubSub);
                    if (!string.IsNullOrEmpty(accessToken))
                    {
                        await ravenbotApi.UpdateUserSettingsAsync(user.Id);
                        sessionManager.SendPubSubToken(session, accessToken);
                    }
                    lastPubsubPush = utcNow;
                }
            }
        }

        private void PushVillageInfo(DateTime utcNow)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session != null)
            {
                var elapsed = utcNow - lastVillageInfoPush;
                if (elapsed >= villageInfoPushInterval)
                {
                    lastVillageInfoPush = utcNow;
                    sessionManager.SendVillageInfo(session);
                }
            }
        }

        private void PushPermissionDataInfo(DateTime utcNow)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session != null)
            {
                var elapsed = utcNow - lastPermissionInfoPush;
                if (elapsed >= permissionInfoPushInterval)
                {
                    lastPermissionInfoPush = utcNow;
                    sessionManager.SendSessionSettings(session);
                }
            }
        }

        private void PushGameEvents()
        {
            // what waits for this streamer goes to their newest connection; while none is up it keeps waiting
            var connection = tcpConnectionProvider.GetLatestConnection(this.sessionToken.UserId);
            if (connection == null)
            {
                return;
            }

            var pending = tcpConnectionProvider.GetPendingEvents(this.sessionToken.UserId);
            if (pending.Count > 0)
            {
                connection.Deliver(pending, message => logger.LogWarning("[" + sessionToken.UserName + "] " + message));
            }
        }

        private void PushExpMultiplier(DateTime utcNow)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session != null)
            {
                var elapsed = utcNow - lastExpMultiPush;
                if (elapsed >= ExpMultiplierPushInterval)
                {
                    lastExpMultiPush = utcNow;
                    sessionManager.SendExpMultiplier(session);
                }
            }
        }

        protected void UpdateResources(
            GameData gameData,
            DataModels.GameSession session,
            DataModels.Character character,
            DataModels.Resources resources)
        {
            var gameEvent = gameData.CreateSessionEvent(GameEventType.ResourceUpdate, session,
                new ResourceUpdate
                {
                    CharacterId = character.Id,
                    //FishAmount = resources.Fish,
                    //OreAmount = resources.Ore,
                    //WheatAmount = resources.Wheat,
                    //WoodAmount = resources.Wood,
                    CoinsAmount = resources.Coins
                });

            gameData.EnqueueGameEvent(gameEvent);
        }

        /// <summary>
        ///     The server owns every character's coins and the game shows what this sends (ResourceUpdate, the whole
        ///     amount, never a change). Sent when the coins change, the first time a character is seen (the coins may
        ///     have changed after the game got them with the character), and again every minute, so a game that changed
        ///     its own number (0.9.6 took gifted coins off after the server had already sent the new amount, and showed
        ///     minus the gift) is put right.
        /// </summary>
        private void SyncCharacterResources(DataModels.GameSession session, Character character, DateTime utcNow)
        {
            var resources = gameData.GetResources(character);
            if (resources == null) return;

            var known = reportedCoinsAmount.TryGetValue(character.Id, out var reported);
            var due = !coinsReportedAt.TryGetValue(character.Id, out var reportedAt) || utcNow - reportedAt >= CoinsResendInterval;
            if (known && reported == resources.Coins && !due)
            {
                return;
            }

            reportedCoinsAmount[character.Id] = resources.Coins;
            coinsReportedAt[character.Id] = utcNow;
            UpdateResources(gameData, session, character, resources);
        }


        private void UpdateSessionTasks(DateTime utcNow)
        {
            var session = gameData.GetSession(sessionToken.SessionId);
            if (session == null)
                return;

            // force keep a session alive if we are connected here
            session.Stopped = null;
            session.Status = (int)SessionStatus.Active;
            session.Updated = utcNow;

            var village = GetTaskProcessor(VillageProcessorName);
            if (village != null)
                village.Process(logger, gameData, null, session, null, null, null);

            // process streamer and quests and achievements
            var quest = GetTaskProcessor(QuestProcessorName);
            quest.Process(logger, gameData, null, session, null, null, null);

            var achievement = GetTaskProcessor(AchievementProcessorName);
            achievement.Process(logger, gameData, null, session, null, null, null);

            var characters = gameData.GetActiveSessionCharacters(session);
            if (characters.Count > 0)
            {
                var loyalty = GetTaskProcessor(LoyaltyProcessorName);
                var clan = GetTaskProcessor(ClanProcessorName);
                var rested = GetTaskProcessor(RestedProcessorName);

                foreach (var character in characters)
                {
                    //if (character.CharacterIndex == 0)
                    //{
                    //    var inventory = inventoryProvider.Get(character.Id);
                    //    inventory.AddPatreonTierRewards();
                    //}
                    var user = gameData.GetUser(character.UserId);
                    var inventory = inventoryProvider.Get(character.Id);
                    SyncCharacterResources(session, character, utcNow);
                    UpdateActiveStatusEffects(utcNow, character);

                    var state = gameData.GetCharacterState(character.StateId);
                    if (state == null)
                    {
                        state = new DataModels.CharacterState
                        {
                            Id = Guid.NewGuid()
                        };
                        gameData.Add(state);
                        character.StateId = state.Id;
                    }

                    rested.Process(logger, gameData, inventory, session, user, character, state);
                    clan.Process(logger, gameData, inventory, session, user, character, state);
                    loyalty.Process(logger, gameData, inventory, session, user, character, state);

                    achievement.Process(logger, gameData, inventory, session, user, character, state);
                    quest.Process(logger, gameData, inventory, session, user, character, state);

                    if (string.IsNullOrEmpty(state.Task)
                        || (state.InOnsen ?? false)
                        || (state.InDungeon ?? false)
                        || state.InArena
                        || state.InRaid
                        || state.Island == "War")
                    {
                        continue;
                    }

                    var taskName = state.Task;
                    if (string.IsNullOrEmpty(state.Island))
                    {
                        taskName = "Sailing";
                    }

                    var task = GetTaskProcessor(taskName);
                    if (task != null)
                        task.Process(logger, gameData, inventory, session, user, character, state);
                }
            }
        }

        private void UpdateActiveStatusEffects(DateTime utcNow, Character character)
        {
            var effects = gameData.GetCharacterStatusEffects(character.Id).ToList();
            if (effects.Count > 0)
            {
                foreach (var effect in effects)
                {
                    if (effect.LastUpdateUtc < activatedUtc)
                    {
                        effect.LastUpdateUtc = DateTime.UtcNow;
                    }

                    var elapsed = utcNow - effect.LastUpdateUtc;

                    if (effect.ExpiresUtc > utcNow && (effect.Duration == 0 || effect.TimeLeft == 0))
                    {
                        effect.TimeLeft = (effect.ExpiresUtc - utcNow).TotalSeconds; // was the wrong way round: negative, so it ended at once
                        effect.Duration = (effect.ExpiresUtc - effect.StartUtc).TotalSeconds;
                    }
                    else
                    {
                        effect.TimeLeft -= elapsed.TotalSeconds;
                    }

                    effect.LastUpdateUtc = utcNow;

                    if (effect.TimeLeft <= 0)//if (utcNow >= effect.ExpiresUtc)
                    {
                        gameData.Remove(effect);
                    }
                }
            }
        }

        private ITaskProcessor GetTaskProcessor(string task)
        {
            if (taskProcessors.TryGetValue(task, out var type))
            {
                return type;
            }
            return null;
        }

        private void RegisterProcessor<T>(string taskName) where T : ITaskProcessor, new()
        {
            taskProcessors[taskName] = new T();

            taskProcessors[taskName].SetExtensionConnectionProvider(extensionConnectionProvider);
            taskProcessors[taskName].SetTcpSocketApiConnectionProvider(tcpConnectionProvider);
        }
    }
}
