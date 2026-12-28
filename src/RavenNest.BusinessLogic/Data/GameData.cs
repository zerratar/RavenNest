using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using MessagePack;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Game;
using RavenNest.BusinessLogic.Game.Processors.Tasks;
using RavenNest.BusinessLogic.Net;
using RavenNest.DataModels;
using ItemFilter = RavenNest.Models.ItemFilter;

namespace RavenNest.BusinessLogic.Data
{
    public partial class GameData : IDisposable
    {
        #region Settings
        private const int BackupInterval = 60 * 60 * 1000; // once per hour
        private const int SaveInterval = 2000; // 10_000
        private const int SaveMaxBatchSize = 50;
        /// <summary>
        ///     How stale a session's last update may be before GetActiveSessions stops counting it
        ///     as active.
        /// </summary>
        /// <remarks>
        ///     This was 1 second, which is not a timeout so much as a sampling window: a session
        ///     only counted if its heartbeat happened to land inside the last second of whenever
        ///     the question was asked. Player and stream counts therefore changed on every refresh
        ///     with no disconnections behind it, on the admin overview, on /admin/sessions and on
        ///     the public towns page alike.
        ///
        ///     GameProcessorManager runs the game loop on a 100ms sleep and UpdateSessionTasks
        ///     writes session.Updated unthrottled on every pass, so a connected session refreshes
        ///     about ten times a second. Five seconds is fifty passes of headroom, which a garbage
        ///     collection pause or a slow tick cannot eat through.
        ///
        ///     Raising it costs little in the other direction: a session that has genuinely gone
        ///     lingers for a few seconds longer, and one that stopped cleanly is excluded by its
        ///     Stopped timestamp regardless of this.
        /// </remarks>
        public const float SessionTimeoutSeconds = 5f;
        #endregion

        #region Private members

        private readonly IRavenfallDbContextProvider db;
        private readonly ITcpSocketApiConnectionProvider tcpConnectionProvider;
        private readonly Net.V2.GameEventRouter eventRouter;
        private readonly ILogger logger;
        private readonly IKernel kernel;
        private readonly IQueryBuilder queryBuilder;

        private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, CharacterSessionState>> characterSessionStates = new();

        private readonly ConcurrentDictionary<Guid, SessionState> sessionStates = new();

        private readonly EntitySet<ServerSettings> serverSettings;

        private readonly EntitySet<Agreements> agreements;
        private readonly EntitySet<DailyAggregatedMarketplaceData> dailyAggregatedMarketplaceData;
        private readonly EntitySet<DailyAggregatedEconomyReport> dailyAggregatedEconomyReport;

        private readonly EntitySet<UserLoyalty> loyalty;
        private readonly EntitySet<UserProperty> userProperties;
        private readonly EntitySet<ClientDevice> clientDevices;
        private readonly EntitySet<VillageRoad> villageRoads;
        private readonly EntitySet<VillageDecor> villageDecor;
        private readonly EntitySet<VillageDecorUnlock> villageDecorUnlocks;
        private readonly EntitySet<VillageDecorGift> villageDecorGifts;
        private readonly EntitySet<VillageDecorGiftLog> villageDecorGiftLogs;
        private readonly EntitySet<WikiPage> wikiPages;
        private readonly EntitySet<WikiRevision> wikiRevisions;
        private readonly EntitySet<CharacterQuest> characterQuests;
        private readonly EntitySet<CharacterQuestStats> characterQuestStats;
        private readonly EntitySet<StreamQuest> streamQuests;
        private readonly EntitySet<StreamQuestContribution> streamQuestContributions;
        private readonly EntitySet<ClanActivity> clanActivity;
        private readonly EntitySet<StreamerQuest> streamerQuests;
        private readonly EntitySet<StreamerQuestEntry> streamerQuestEntries;
        private readonly EntitySet<StreamerQuestBudget> streamerQuestBudgets;
        private readonly EntitySet<VillageStory> villageStories;
        private readonly EntitySet<VillageStoryHelper> villageStoryHelpers;
        private readonly EntitySet<StreamerUnlock> streamerUnlocks;
        private readonly EntitySet<BoatLookUnlock> boatLookUnlocks;
        private readonly EntitySet<UserLoyaltyRank> loyaltyRanks;
        private readonly EntitySet<UserLoyaltyReward> loyaltyRewards;
        private readonly EntitySet<UserClaimedLoyaltyReward> claimedLoyaltyRewards;
        private readonly EntitySet<UserNotification> notifications;

        private readonly EntitySet<VendorItem> vendorItems;

        private readonly EntitySet<Achievement> achievements;
        private readonly EntitySet<UserAchievement> userAchievements;
        private readonly EntitySet<CharacterAchievement> characterAchievements;
        private readonly EntitySet<CharacterStatusEffect> characterStatusEffects;

        private readonly EntitySet<CharacterClanInvite> clanInvites;
        private readonly EntitySet<Clan> clans;
        private readonly EntitySet<ClanRole> clanRoles;
        private readonly EntitySet<ClanSkill> clanSkills;
        private readonly EntitySet<ClanRolePermissions> clanRolePermissions;
        private readonly EntitySet<CharacterClanSkillCooldown> characterClanSkillCooldown;

        private readonly EntitySet<MarketItemTransaction> marketTransactions;
        private readonly EntitySet<VendorTransaction> vendorTransaction;

        private readonly EntitySet<CharacterClanMembership> clanMemberships;

        private readonly EntitySet<UserPatreon> patreons;
        private readonly EntitySet<UserAccess> userAccess;
        private readonly EntitySet<CharacterSessionActivity> characterSessionActivities;
        private readonly EntitySet<SyntyAppearance> syntyAppearances;
        private readonly EntitySet<Character> characters;
        private readonly EntitySet<CharacterState> characterStates;
        private readonly EntitySet<GameSession> gameSessions;
        private readonly EntitySet<ExpMultiplierEvent> expMultiplierEvents;
        private readonly EntitySet<GameEvent> gameEvents;
        private readonly EntitySet<ItemStatusEffect> itemStatusEffects;
        private readonly EntitySet<Pet> pets;

        private readonly EntitySet<UserBankItem> userBankItems;
        private readonly EntitySet<ClanBankItem> clanBankItems;
        private readonly EntitySet<ClanBankLog> clanBankLog;
        private readonly EntitySet<StreamerShopListing> streamerShopListings;
        private readonly EntitySet<StreamerShopTransaction> streamerShopTransactions;
        private readonly EntitySet<ClanImage> clanImages;
        private readonly EntitySet<ClanBankWithdrawalLimit> clanBankLimits;
        private readonly EntitySet<ClanJoinRequest> clanJoinRequests;
        private readonly EntitySet<ClanPageSettings> clanPageSettings;
        private readonly EntitySet<CharacterSkillBuild> characterSkillBuilds;
        private readonly EntitySet<StreamTower> streamTowers;
        private readonly EntitySet<TowerClear> towerClears;
        private readonly EntitySet<TowerClimber> towerClimbers;
        private readonly EntitySet<TowerClearFighter> towerClearFighters;
        private readonly EntitySet<PatreonSupporter> patreonSupporters;
        private readonly EntitySet<CharacterLegendary> characterLegendaries;
        private readonly EntitySet<LegendaryFind> legendaryFinds;
        private readonly EntitySet<ClanPost> clanPosts;
        private readonly EntitySet<ClanPostReport> clanPostReports;
        private readonly EntitySet<InventoryItem> inventoryItems;
        private readonly EntitySet<ResourceItemDrop> resourceItemDrops;
        private readonly EntitySet<ItemDrop> itemDrops;

        private readonly EntitySet<ItemAttribute> itemAttributes;
        private readonly EntitySet<RedeemableItem> redeemableItems;

        private readonly EntitySet<ItemRecipe> itemRecipes;
        private readonly EntitySet<ItemRecipeIngredient> itemRecipeIngredients;

        private readonly EntitySet<MarketItem> marketItems;
        private readonly EntitySet<Item> items;
        private readonly EntitySet<NPC> npcs;
        private readonly EntitySet<NPCItemDrop> npcItemDrops;
        private readonly EntitySet<NPCSpawn> npcSpawns;
        private readonly EntitySet<ItemCraftingRequirement> itemCraftingRequirements;
        private readonly EntitySet<Resources> resources;
        private readonly EntitySet<Statistics> statistics;
        private readonly EntitySet<CharacterSkillRecord> characterSkillRecords;
        private readonly EntitySet<Skills> characterSkills;
        private readonly EntitySet<Skill> skills;
        private readonly EntitySet<PatreonSettings> patreonSettings;

        private readonly EntitySet<User> users;
        private readonly EntitySet<GameClient> gameClients;
        private readonly EntitySet<Village> villages;
        private readonly EntitySet<VillageHouse> villageHouses;

        private readonly IEntitySet[] entitySets;
        private readonly GameDataBackupProvider backupProvider;
        private ITimeoutHandle scheduleHandler;
        private ITimeoutHandle backupHandler;
        private TypedItems typedItems;
        private ObsoleteItems obsoleteItems;

        public ObsoleteItems ObsoleteItems => obsoleteItems;

        #endregion

        #region Public members
        public GameClient Client { get; private set; }
        public object SyncLock { get; } = new object();
        public bool InitializedSuccessful { get; } = false;

        public BotStats Bot { get; set; } = new BotStats();
        public PatreonSettings Patreon { get; set; }
        #endregion

        #region Game Data Construction

        private readonly Type[] dataTypes = new[] {
                typeof(UserLoyalty),
                typeof(ClanRole),
                typeof(Clan),
                typeof(ClanRolePermissions),
                typeof(CharacterClanSkillCooldown),
                //typeof(CharacterClanInvite),
                typeof(CharacterClanMembership),
                typeof(CharacterSkillRecord),
                typeof(ClanSkill),
                typeof(UserClaimedLoyaltyReward),
                typeof(UserPatreon),
                typeof(UserProperty),
                typeof(ClientDevice),
                typeof(VillageRoad),
                typeof(VillageDecor),
                typeof(VillageDecorUnlock),
                typeof(VillageDecorGift),
                typeof(VillageDecorGiftLog),
                typeof(WikiPage),
                typeof(WikiRevision),
                typeof(CharacterQuest),
                typeof(CharacterQuestStats),
                typeof(StreamQuest),
                typeof(StreamQuestContribution),
                typeof(ClanActivity),
                typeof(CharacterAchievement),
                typeof(StreamerQuest),
                typeof(StreamerQuestEntry),
                typeof(StreamerQuestBudget),
                typeof(VillageStory),
                typeof(VillageStoryHelper),
                typeof(StreamerUnlock),
                typeof(BoatLookUnlock),
                typeof(SyntyAppearance),
                typeof(Character),
                typeof(CharacterState),
                typeof(InventoryItem),
                typeof(Item),
                typeof(User),
                typeof(ItemAttribute),
                typeof(RedeemableItem),
                typeof(Pet),
                typeof(ResourceItemDrop),
                typeof(ItemDrop),
                typeof(VendorItem),
                //typeof(UserNotification),
                typeof(MarketItemTransaction),
                typeof(VendorTransaction),
                typeof(UserAccess),
                typeof(GameSession),
                typeof(Village),
                typeof(VillageHouse),
                typeof(Resources),
                typeof(Skills),
                typeof(PatreonSettings),
                typeof(Statistics),
                typeof(MarketItem),
                typeof(ItemCraftingRequirement),
                typeof(CharacterSessionActivity),
                typeof(Agreements),
                typeof(ServerSettings),
                typeof(UserBankItem),
                typeof(ClanBankItem),
                typeof(ClanBankLog),
                typeof(ClanBankWithdrawalLimit),
                typeof(ClanJoinRequest),
                typeof(ClanPageSettings),
                typeof(CharacterSkillBuild),
                typeof(StreamTower),
                typeof(TowerClear),
                typeof(TowerClimber),
                typeof(TowerClearFighter),
                typeof(PatreonSupporter),
                typeof(CharacterLegendary),
                typeof(LegendaryFind),
                typeof(ClanPost),
                typeof(ClanPostReport),
                typeof(StreamerShopListing),
                typeof(StreamerShopTransaction),
                typeof(ClanImage),
                typeof(ExpMultiplierEvent),
                typeof(ItemRecipe),
                typeof(ItemRecipeIngredient),
                typeof(CharacterStatusEffect),
                typeof(ItemStatusEffect)
        };

        public GameData(
            GameDataBackupProvider backupProvider,
            GameDataMigration dataMigration,
            IRavenfallDbContextProvider db,
            ILogger<GameData> logger,
            IKernel kernel,
            IQueryBuilder queryBuilder,
            ITcpSocketApiConnectionProvider tcpConnectionProvider,
            Net.V2.GameEventRouter eventRouter)
        {
            try
            {
                this.db = db;
                this.logger = logger;
                this.kernel = kernel;
                this.queryBuilder = queryBuilder;
                this.backupProvider = backupProvider;
                this.tcpConnectionProvider = tcpConnectionProvider;
                this.eventRouter = eventRouter;

                var stopWatch = new Stopwatch();
                stopWatch.Start();

                // Missing tables and columns are added before anything reads or writes them.
                DatabaseSchema.Ensure(db, logger);


                logger.LogInformation($"Loading dataset from database.");
                #region Data Load
                using (var ctx = this.db.Get())
                {
                    agreements = new EntitySet<Agreements>(ctx.Agreements.ToList());

                    serverSettings = new EntitySet<ServerSettings>(ctx.ServerSettings.ToList());

                    itemStatusEffects = new EntitySet<DataModels.ItemStatusEffect>(ctx.ItemStatusEffect.ToList());
                    itemStatusEffects.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    characterStatusEffects = new EntitySet<DataModels.CharacterStatusEffect>(ctx.CharacterStatusEffect.ToList());
                    characterStatusEffects.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    itemDrops = new EntitySet<ItemDrop>(ctx.ItemDrop.ToList());
                    itemDrops.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    resourceItemDrops = new EntitySet<ResourceItemDrop>(ctx.ResourceItemDrop.ToList());
                    resourceItemDrops.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    patreonSettings = new EntitySet<PatreonSettings>(ctx.PatreonSettings.ToList());

                    dailyAggregatedMarketplaceData = new EntitySet<DailyAggregatedMarketplaceData>(ctx.DailyAggregatedMarketplaceData.ToList());
                    dailyAggregatedEconomyReport = new EntitySet<DailyAggregatedEconomyReport>(ctx.DailyAggregatedEconomyReport.ToList());

                    loyalty = new EntitySet<UserLoyalty>(ctx.UserLoyalty.ToList());
                    loyalty.RegisterLookupGroup(nameof(User), x => x.UserId);
                    loyalty.RegisterLookupGroup("Streamer", x => x.StreamerUserId);

                    pets = new EntitySet<Pet>(ctx.Pet.ToList());
                    pets.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    itemRecipes = new EntitySet<DataModels.ItemRecipe>(ctx.ItemRecipe.ToList());
                    itemRecipes.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    itemRecipeIngredients = new EntitySet<DataModels.ItemRecipeIngredient>(ctx.ItemRecipeIngredient.ToList());
                    itemRecipeIngredients.RegisterLookupGroup(nameof(ItemRecipe), x => x.RecipeId);
                    itemRecipeIngredients.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    redeemableItems = new EntitySet<RedeemableItem>(ctx.RedeemableItem.ToList());
                    redeemableItems.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    userProperties = new EntitySet<UserProperty>(ctx.UserProperty.ToList());
                    userProperties.RegisterLookupGroup(nameof(User), x => x.UserId);

                    clientDevices = new EntitySet<ClientDevice>(ctx.ClientDevice.ToList());
                    clientDevices.RegisterLookupGroup(nameof(User), x => x.UserId);

                    villageRoads = new EntitySet<VillageRoad>(ctx.VillageRoad.ToList());
                    villageRoads.RegisterLookupGroup(nameof(Village), x => x.VillageId);
                    villageDecor = new EntitySet<VillageDecor>(ctx.VillageDecor.ToList());
                    villageDecor.RegisterLookupGroup(nameof(Village), x => x.VillageId);
                    villageDecorUnlocks = new EntitySet<VillageDecorUnlock>(ctx.VillageDecorUnlock.ToList());
                    villageDecorUnlocks.RegisterLookupGroup(nameof(Village), x => x.VillageId);
                    villageDecorGifts = new EntitySet<VillageDecorGift>(ctx.VillageDecorGift.ToList());
                    villageDecorGifts.RegisterLookupGroup(nameof(Village), x => x.VillageId);
                    villageDecorGiftLogs = new EntitySet<VillageDecorGiftLog>(ctx.VillageDecorGiftLog.ToList());
                    wikiPages = new EntitySet<WikiPage>(ctx.WikiPage.ToList());
                    wikiRevisions = new EntitySet<WikiRevision>(ctx.WikiRevision.ToList());
                    wikiRevisions.RegisterLookupGroup(nameof(WikiPage), x => x.PageId);
                    characterQuests = new EntitySet<CharacterQuest>(ctx.CharacterQuest.ToList());
                    characterQuests.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    characterQuestStats = new EntitySet<CharacterQuestStats>(ctx.CharacterQuestStats.ToList());
                    characterQuestStats.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    streamQuests = new EntitySet<StreamQuest>(ctx.StreamQuest.ToList());
                    streamQuests.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);
                    streamQuestContributions = new EntitySet<StreamQuestContribution>(ctx.StreamQuestContribution.ToList());
                    streamQuestContributions.RegisterLookupGroup(nameof(StreamQuest), x => x.StreamQuestId);
                    clanActivity = new EntitySet<ClanActivity>(ctx.ClanActivity.ToList());
                    clanActivity.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    characterAchievements = new EntitySet<CharacterAchievement>(ctx.CharacterAchievement.ToList());
                    characterAchievements.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    streamerQuests = new EntitySet<StreamerQuest>(ctx.StreamerQuest.ToList());
                    streamerQuests.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);
                    streamerQuestEntries = new EntitySet<StreamerQuestEntry>(ctx.StreamerQuestEntry.ToList());
                    streamerQuestEntries.RegisterLookupGroup(nameof(StreamerQuest), x => x.StreamerQuestId);
                    streamerQuestBudgets = new EntitySet<StreamerQuestBudget>(ctx.StreamerQuestBudget.ToList());
                    streamerQuestBudgets.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);
                    villageStories = new EntitySet<VillageStory>(ctx.VillageStory.ToList());
                    villageStories.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);
                    villageStoryHelpers = new EntitySet<VillageStoryHelper>(ctx.VillageStoryHelper.ToList());
                    villageStoryHelpers.RegisterLookupGroup(nameof(VillageStory), x => x.VillageStoryId);
                    streamerUnlocks = new EntitySet<StreamerUnlock>(ctx.StreamerUnlock.ToList());
                    streamerUnlocks.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);

                    boatLookUnlocks = new EntitySet<BoatLookUnlock>(ctx.BoatLookUnlock.ToList());
                    boatLookUnlocks.RegisterLookupGroup(nameof(User), x => x.UserId);

                    loyaltyRanks = new EntitySet<UserLoyaltyRank>(ctx.UserLoyaltyRank.ToList());

                    loyaltyRewards = new EntitySet<UserLoyaltyReward>(ctx.UserLoyaltyReward.ToList());
                    //loyaltyRewards.RegisterLookupGroup(nameof(UserLoyaltyRank), x => x.RankId);

                    userAccess = new EntitySet<UserAccess>(ctx.UserAccess.ToList());
                    userAccess.RegisterLookupGroup(nameof(User), x => x.UserId);

                    claimedLoyaltyRewards = new EntitySet<UserClaimedLoyaltyReward>(ctx.UserClaimedLoyaltyReward.ToList());
                    claimedLoyaltyRewards.RegisterLookupGroup(nameof(User), x => x.UserId);
                    claimedLoyaltyRewards.RegisterLookupGroup(nameof(UserLoyaltyReward), x => x.RewardId);
                    claimedLoyaltyRewards.RegisterLookupGroup(nameof(Character), x => x.CharacterId.GetValueOrDefault());

                    characterSessionActivities = new EntitySet<CharacterSessionActivity>(ctx.CharacterSessionActivity.ToList());
                    characterSessionActivities.RegisterLookupGroup(nameof(GameSession), x => x.SessionId);
                    characterSessionActivities.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    characterSessionActivities.RegisterLookupGroup(nameof(User), x => x.UserId);

                    clanInvites = new EntitySet<CharacterClanInvite>(
                        ctx.CharacterClanInvite.ToList());
                    clanInvites.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    clanInvites.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    clanInvites.RegisterLookupGroup(nameof(User), x => x.InviterUserId.GetValueOrDefault());

                    patreons = new EntitySet<UserPatreon>(ctx.UserPatreon.ToList());
                    patreons.RegisterLookupGroup(nameof(User), x => x.UserId.GetValueOrDefault());

                    notifications = new EntitySet<UserNotification>(
                        ctx.UserNotification.ToList());
                    notifications.RegisterLookupGroup(nameof(User), x => x.UserId);

                    expMultiplierEvents = new EntitySet<ExpMultiplierEvent>(
                        ctx.ExpMultiplierEvent.ToList());

                    syntyAppearances = new EntitySet<SyntyAppearance>(ctx.SyntyAppearance.ToList());
                    characters = new EntitySet<Character>(ctx.Character.ToList());

                    characters.RegisterLookupGroup(nameof(User), x => x.UserId);
                    characters.RegisterLookupGroup(nameof(GameSession), x => x.UserIdLock.GetValueOrDefault());

                    characterStates = new EntitySet<CharacterState>(ctx.CharacterState.ToList());
                    gameSessions = new EntitySet<GameSession>(ctx.GameSession.ToList());
                    gameSessions.RegisterLookupGroup(nameof(User), x => x.UserId);

                    // we can still store the game events, but no need to load them on startup as the DB will quickly be filled.
                    // and take a long time to load
                    gameEvents = new EntitySet<GameEvent>(new List<GameEvent>(), false);
                    //gameEvents.RegisterLookupGroup(nameof(GameSession), x => x.GameSessionId);
                    gameEvents.RegisterLookupGroup(nameof(User), x => x.UserId);

                    userBankItems = new EntitySet<UserBankItem>(ctx.UserBankItem.ToList());
                    userBankItems.RegisterLookupGroup(nameof(User), x => x.UserId);

                    // Reading a clan bank always means reading one clan, so that is the lookup.
                    clanBankItems = new EntitySet<ClanBankItem>(ctx.ClanBankItem.ToList());
                    clanBankItems.RegisterLookupGroup(nameof(Clan), x => x.ClanId);

                    // Two lookups: the log tab reads a clan, the daily allowance reads a character.
                    clanBankLog = new EntitySet<ClanBankLog>(ctx.ClanBankLog.ToList());
                    clanBankLog.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    clanBankLog.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    clanBankLimits = new EntitySet<ClanBankWithdrawalLimit>(ctx.ClanBankWithdrawalLimit.ToList());
                    clanBankLimits.RegisterLookupGroup(nameof(Clan), x => x.ClanId);

                    clanJoinRequests = new EntitySet<ClanJoinRequest>(ctx.ClanJoinRequest.ToList());
                    clanJoinRequests.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    clanJoinRequests.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    clanPageSettings = new EntitySet<ClanPageSettings>(ctx.ClanPageSettings.ToList());
                    clanPageSettings.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    characterSkillBuilds = new EntitySet<CharacterSkillBuild>(ctx.CharacterSkillBuild.ToList());
                    characterSkillBuilds.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    streamTowers = new EntitySet<StreamTower>(ctx.StreamTower.ToList());
                    streamTowers.RegisterLookupGroup(nameof(User), x => x.UserId);
                    towerClears = new EntitySet<TowerClear>(ctx.TowerClear.ToList());
                    towerClears.RegisterLookupGroup(nameof(User), x => x.UserId);
                    towerClimbers = new EntitySet<TowerClimber>(ctx.TowerClimber.ToList());
                    towerClimbers.RegisterLookupGroup(nameof(User), x => x.UserId);
                    towerClearFighters = new EntitySet<TowerClearFighter>(ctx.TowerClearFighter.ToList());
                    towerClearFighters.RegisterLookupGroup(nameof(TowerClear), x => x.ClearId);
                    towerClearFighters.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    patreonSupporters = new EntitySet<PatreonSupporter>(ctx.PatreonSupporter.ToList());
                    characterLegendaries = new EntitySet<CharacterLegendary>(ctx.CharacterLegendary.ToList());
                    characterLegendaries.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    legendaryFinds = new EntitySet<LegendaryFind>(ctx.LegendaryFind.ToList());
                    legendaryFinds.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    clanPosts = new EntitySet<ClanPost>(ctx.ClanPost.ToList());
                    clanPosts.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    clanPostReports = new EntitySet<ClanPostReport>(ctx.ClanPostReport.ToList());

                    // The tavern shelves: one streamer's listings, and the sales report reads one streamer's
                    // sales; the per viewer limit reads one listing's sales.
                    streamerShopListings = new EntitySet<StreamerShopListing>(ctx.StreamerShopListing.ToList());
                    streamerShopListings.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);
                    streamerShopTransactions = new EntitySet<StreamerShopTransaction>(ctx.StreamerShopTransaction.ToList());
                    streamerShopTransactions.RegisterLookupGroup(nameof(User), x => x.StreamerUserId);
                    streamerShopTransactions.RegisterLookupGroup(nameof(StreamerShopListing), x => x.ListingId);
                    clanImages = new EntitySet<ClanImage>(ctx.ClanImage.ToList());
                    clanImages.RegisterLookupGroup(nameof(User), x => x.UserId);
                    clanImages.RegisterLookupGroup(nameof(Clan), x => x.ClanId);

                    vendorItems = new EntitySet<VendorItem>(ctx.VendorItem.ToList());
                    vendorItems.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    inventoryItems = new EntitySet<InventoryItem>(ctx.InventoryItem.ToList());
                    inventoryItems.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    inventoryItems.EntityChanged += (item, _) => InventoryItemChanged?.Invoke(item);

                    itemAttributes = new EntitySet<ItemAttribute>(ctx.ItemAttribute.ToList());

                    marketItems = new EntitySet<MarketItem>(ctx.MarketItem.ToList());
                    marketItems.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    items = new EntitySet<Item>(ctx.Item.ToList());

                    npcs = new EntitySet<NPC>(ctx.NPC.ToList());
                    npcSpawns = new EntitySet<NPCSpawn>(ctx.NPCSpawn.ToList());
                    npcSpawns.RegisterLookupGroup(nameof(NPC), x => x.NpcId);

                    npcItemDrops = new EntitySet<NPCItemDrop>(ctx.NPCItemDrop.ToList());
                    npcItemDrops.RegisterLookupGroup(nameof(NPC), x => x.NpcId);

                    itemCraftingRequirements = new EntitySet<ItemCraftingRequirement>(
                        ctx.ItemCraftingRequirement.ToList());
                    itemCraftingRequirements.RegisterLookupGroup(nameof(Item), x => x.ItemId);

                    clans = new EntitySet<Clan>(ctx.Clan.ToList());
                    clans.RegisterLookupGroup(nameof(User), x => x.UserId);

                    clanRoles = new EntitySet<ClanRole>(ctx.ClanRole.ToList());
                    clanRoles.RegisterLookupGroup(nameof(Clan), x => x.ClanId);

                    clanRolePermissions = new EntitySet<ClanRolePermissions>(ctx.ClanRolePermissions.ToList());
                    clanRolePermissions.RegisterLookupGroup(nameof(ClanRole), x => x.ClanRoleId);

                    characterClanSkillCooldown = new EntitySet<CharacterClanSkillCooldown>(ctx.CharacterClanSkillCooldown.ToList());
                    characterClanSkillCooldown.RegisterLookupGroup(nameof(Character), x => x.CharacterId);
                    characterClanSkillCooldown.RegisterLookupGroup(nameof(Skill), x => x.SkillId);

                    clanMemberships = new EntitySet<CharacterClanMembership>(
                        ctx.CharacterClanMembership.ToList());
                    clanMemberships.RegisterLookupGroup(nameof(Clan), x => x.ClanId);
                    clanMemberships.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    villages = new EntitySet<Village>(ctx.Village.ToList());
                    villages.RegisterLookupGroup(nameof(User), x => x.UserId);

                    villageHouses = new EntitySet<VillageHouse>(
                        ctx.VillageHouse.ToList());

                    villageHouses.RegisterLookupGroup(nameof(Village), x => x.VillageId);

                    resources = new EntitySet<Resources>(
                        ctx.Resources.ToList());

                    statistics = new EntitySet<Statistics>(
                        ctx.Statistics.ToList());

                    characterSkillRecords = new EntitySet<CharacterSkillRecord>(
                        ctx.CharacterSkillRecord.ToList());

                    characterSkillRecords.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    characterSkills = new EntitySet<Skills>(ctx.Skills.ToList());
                    clanSkills = new EntitySet<ClanSkill>(ctx.ClanSkill.ToList());
                    clanSkills.RegisterLookupGroup(nameof(Clan), x => x.ClanId);

                    vendorTransaction = new EntitySet<VendorTransaction>(
                        ctx.VendorTransaction.ToList());
                    vendorTransaction.RegisterLookupGroup(nameof(Item), x => x.ItemId);
                    vendorTransaction.RegisterLookupGroup(nameof(Character), x => x.CharacterId);

                    marketTransactions = new EntitySet<MarketItemTransaction>(ctx.MarketItemTransaction.ToList());
                    marketTransactions.RegisterLookupGroup(nameof(Item), x => x.ItemId);
                    marketTransactions.RegisterLookupGroup(nameof(Character) + "Seller", x => x.SellerCharacterId);
                    marketTransactions.RegisterLookupGroup(nameof(Character) + "Buyer", x => x.BuyerCharacterId);


                    skills = new EntitySet<Skill>(ctx.Skill.ToList());
                    users = new EntitySet<User>(ctx.User.ToList());
                    gameClients = new EntitySet<GameClient>(ctx.GameClient.ToList());

                    Client = gameClients.Entities.First();
                    Patreon = patreonSettings.Entities.FirstOrDefault();

                    entitySets = new IEntitySet[]
                    {
                        redeemableItems,
                        clientDevices,
                        villageRoads,
                        villageDecor,
                        villageDecorUnlocks,
                        villageDecorGifts,
                        villageDecorGiftLogs,
                        wikiPages,
                        wikiRevisions,
                        characterQuests,
                        characterQuestStats,
                        streamQuests,
                        streamQuestContributions,
                        clanActivity,
                        characterAchievements,
                        streamerQuests,
                        streamerQuestEntries,
                        streamerQuestBudgets,
                        villageStories,
                        villageStoryHelpers,
                        streamerUnlocks,
                        boatLookUnlocks,
                        serverSettings,
                        itemAttributes,
                        dailyAggregatedMarketplaceData,
                        dailyAggregatedEconomyReport,
                        pets,
                        patreons, loyalty, loyaltyRewards, loyaltyRanks, claimedLoyaltyRewards,
                        expMultiplierEvents, notifications,
                        syntyAppearances, characters, characterStates,
                        userProperties, vendorTransaction,
                        userBankItems,
                        clanBankItems, clanBankLog, clanBankLimits, clanJoinRequests, clanPageSettings, clanPosts, clanPostReports,
                        characterSkillBuilds, streamTowers, towerClears, towerClimbers, towerClearFighters, patreonSupporters,
                        characterLegendaries, legendaryFinds,
                        streamerShopListings, streamerShopTransactions,
                        clanImages,
                        characterSkillRecords,
                        clanRolePermissions,
                        characterClanSkillCooldown,
                        patreonSettings,
                        resourceItemDrops,

                        itemRecipes, itemRecipeIngredients,
                        itemStatusEffects, characterStatusEffects,
                        gameClients,
                        userAccess,
                        vendorItems,
                        itemDrops,
                        items, // so we can update items
                        gameSessions, /*gameEvents, */ inventoryItems, marketItems, marketTransactions,
                        resources, statistics, characterSkills, clanSkills, users, villages, villageHouses,
                        clans, clanRoles, clanMemberships, clanInvites, agreements,
                        npcs, npcSpawns, npcItemDrops, itemCraftingRequirements, characterSessionActivities
                    };
                }
                #endregion

                #region Data Restoration
                // Changes a save could not write before the server stopped go back in as unsaved changes, over the
                // database as it was loaded; the first save writes the difference. The database is never emptied.
                logger.LogInformation($"Checking for pending changes.");
                foreach (var entitySet in entitySets)
                {
                    try
                    {
                        var restored = backupProvider.RestorePendingChanges(entitySet);
                        if (restored != null)
                        {
                            logger.LogWarning("Restored " + restored);
                        }
                    }
                    catch (Exception exc)
                    {
                        logger.LogError("Could not restore the pending changes of " + entitySet.GetName() + ", server start interrupted: " + exc.Message);
                        throw;
                    }
                }
                #endregion

                #region Post Data Load - Transformations

                logger.LogInformation($"Post processing dataset.");

                // first: before the known items are looked up by name, and before the stacks are merged
                MergeDuplicateItems();

                MigrateTwitchUserAccess();
                RemoveCharactersWithoutSkills();

                //RemoveDanglingEntities();

                EnsureGatheringAndAlchemy();

                EnsureCharacterSkillRecords();
                EnsureMagicAttributes();
                //EnsureResources();

                //FixVillageLevels();
                //TransformExperience();
                //RemoveBadUsers(users);

                ProcessInventoryItems(inventoryItems);
                //RemoveEmptyPlayers();

                EnsureClanLevels(clans);
                EnsureClanBankLimits(clans);
                EnsureStubbleAndScars();
                EnsureClanBankPermission();
                WikiImport.EnsureImported(this, logger);
#warning TODO: Enable the EnsureExpMultipliersWithinBounds later, for now we need to allow players to remain their 100x
                //EnsureExpMultipliersWithinBounds(expMultiplierEvents);
                EnsureCraftingRequirements(items);
                //MergeLoyaltyData(loyalty);

                MergeClans();

                RemoveDuplicatedClanMembers();

                //MergeAccounts();
                //UpgradeVillageLevels();
                //MergeVillages();

                EnsureDisenchantedNames(); // before the merge: a plain stack again
                MergeInventoryItems();
                EnsureClassGear(); // before the prices: a piece is worth what it is made of
                EnsureDarkFortress(); // the same, for the Dreadforged pieces
                EnsureFabled(); // the honest woodcutter's axes (after it: a price of 1 is theirs, not a vendor's)
                EnsureDaggers(); // after the class gear (its Leather), before the prices (a dagger is worth its recipe)
                EnsureDisenchantedFreed(); // after the ones that say which items are soulbound by themselves
                ApplyVendorPrices();
                //ConvertUserResources();

                EnsureItemNamesWithoutApostrophes();
                EnsureThemedGearStats();
                EnsureGems();
                EnsureRookery();
                EnsurePetEggs();
                EnsureExperienceBooks();
                EnsureAmericanSpelling();
                EnsureLegendaries(); // after the prices and gear stats: the Legendaries follow the best of the catalog

                FixVillageHouses();

                MergeData();

                #endregion

                stopWatch.Stop();
                logger.LogInformation($"All database entries loaded in {stopWatch.Elapsed.TotalSeconds} seconds.");
                logger.LogInformation("GameData initialized... Starting kernel...");
                kernel.Start();
                InitializedSuccessful = true;
                CreateBackup();
                ScheduleNextSave();
            }
            catch (Exception exc)
            {
                InitializedSuccessful = false;
                System.IO.File.WriteAllText("ravenfall-error.log", "[" + DateTime.UtcNow + "] " + exc.ToString());
            }
        }

        public void MergeData()
        {
            var mergeData = backupProvider.GetMergeData(dataTypes);
            if (mergeData == null) { return; }
            foreach (var entityType in mergeData.GetEntityTypes())
            {
                if (entityType == null) continue;
                if (entityType == typeof(Resources))
                {
                    var statesToMerge = mergeData.Get<Resources>();
                    if (statesToMerge == null || statesToMerge.Count == 0)
                    {
                        continue;
                    }

                    foreach (var ms in statesToMerge)
                    {
                        var existing = GetResources(ms.Id);
                        if (existing == null)
                        {
                            continue;
                        }

                        if (existing.Coins < ms.Coins)
                        {
                            existing.Coins = ms.Coins;
                        }
                    }
                }
                if (entityType == typeof(CharacterState))
                {
                    var statesToMerge = mergeData.Get<CharacterState>();
                    if (statesToMerge == null || statesToMerge.Count == 0)
                    {
                        continue;
                    }

                    // merge states, if state exists
                    foreach (var ms in statesToMerge)
                    {
                        var existing = GetCharacterState(ms.Id);
                        if (existing == null)
                        {
                            continue;
                        }

                        if (ms.AutoJoinRaidCounter > 0)
                        {
                            existing.AutoJoinRaidCounter = ms.AutoJoinRaidCounter;
                        }

                        if (ms.AutoJoinDungeonCounter > 0)
                        {
                            existing.AutoJoinDungeonCounter = ms.AutoJoinDungeonCounter;
                        }

                        if (ms.IsAutoResting)
                        {
                            existing.IsAutoResting = true;
                        }

                        // if our existing task is null but our merging one is not.
                        // we want to take all data
                        if (string.IsNullOrEmpty(existing.Task) && !string.IsNullOrEmpty(ms.Task))
                        {
                            existing.Task = ms.Task;
                            existing.TaskArgument = ms.TaskArgument;

                            existing.RaidCombatStyle = ms.RaidCombatStyle;
                            existing.DungeonCombatStyle = ms.DungeonCombatStyle;
                            existing.AutoTrainTargetLevel = ms.AutoTrainTargetLevel;
                            existing.AutoRestStart = ms.AutoRestStart;
                            existing.AutoRestTarget = ms.AutoRestTarget;

                            existing.AutoJoinDungeonCount = ms.AutoJoinDungeonCount;
                            existing.AutoJoinDungeonCounter = ms.AutoJoinDungeonCounter;
                            existing.AutoJoinRaidCount = ms.AutoJoinRaidCount;
                            existing.AutoJoinRaidCounter = ms.AutoJoinRaidCounter;

                            existing.IsAutoResting = ms.IsAutoResting;

                            existing.X = ms.X;
                            existing.Y = ms.Y;
                            existing.Z = ms.Z;

                            existing.InOnsen = ms.InOnsen;
                            existing.IsCaptain = ms.IsCaptain;
                            existing.Island = ms.Island;
                        }

                        if (existing.RestedTime < ms.RestedTime)
                        {
                            existing.RestedTime = ms.RestedTime;
                        }
                    }

                    backupProvider.ClearMerge(typeof(CharacterState));
                    backupProvider.ClearMerge(typeof(Resources));
                }
            }
        }

        private void EnsureItemNamesWithoutApostrophes()
        {
            foreach (var item in items.Entities)
            {
                if (string.IsNullOrEmpty(item.Name)) continue;
                if (item.Name.Contains("'"))
                {
                    item.Name = item.Name.Replace("'", "");
                }
            }

            foreach (var recipe in itemRecipes.Entities)
            {
                if (string.IsNullOrEmpty(recipe.Name)) continue;
                if (recipe.Name.Contains("'"))
                {
                    recipe.Name = recipe.Name.Replace("'", "");
                }
            }

            //foreach (var item in vendorItems.Entities)
            //{
            //    if (item.Name.Contains("'"))
            //    {
            //        item.Name = item.Name.Replace("'", "");
            //    }
            //}

            foreach (var item in inventoryItems.Entities)
            {
                if (string.IsNullOrEmpty(item.Name)) continue;
                if (item.Name.Contains("'"))
                {
                    item.Name = item.Name.Replace("'", "");
                }
            }

            foreach (var item in marketItems.Entities)
            {
                if (string.IsNullOrEmpty(item.Name)) continue;
                if (item.Name.Contains("'"))
                {
                    item.Name = item.Name.Replace("'", "");
                }
            }

            GetKnownItems();

            // items that exist more than once under one name are merged before any of this: GameData.ItemDuplicates.cs
        }

        private void EnsureGatheringAndAlchemy()
        {
            foreach (var r in characterSkillRecords.Entities)
            {
                var skillLevel = r.SkillLevel;
                if (skillLevel <= 0 || skillLevel >= GameMath.MaxLevel + 10 || double.IsNaN(skillLevel))
                    skillLevel = 1;
                r.SkillLevel = skillLevel;
            }

            foreach (var s in characterSkills.Entities)
            {
                var a = s.AlchemyLevel;
                var g = s.GatheringLevel;
                var t = s.TamingLevel;
                if (a <= 0 || a >= GameMath.MaxLevel + 10 || double.IsNaN(a)) s.AlchemyLevel = 1;
                if (t <= 0 || t >= GameMath.MaxLevel + 10) s.TamingLevel = 1; // Taming arrived at 0 in every row
                if (g <= 0 || g >= GameMath.MaxLevel + 10 || double.IsNaN(g)) s.GatheringLevel = 1;
            }
        }

        public void ReturnMarketplaceItem(MarketItem i)
        {
            var c = GetCharacter(i.SellerCharacterId);
            if (c == null)
            {
                // character does no longer exist. we cant return to sender..
                Remove(i);
                return;
            }

            var existingStacks = GetInventoryItems(i.SellerCharacterId, i.ItemId).FirstOrDefault(x => string.IsNullOrEmpty(x.Enchantment));
            if (existingStacks != null)
            {
                existingStacks.Amount += i.Amount;
                Remove(i);
                return;
            }

            Add(new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = i.SellerCharacterId,
                Enchantment = i.Enchantment,
                Sockets = i.Sockets,
                Flags = i.Flags,
                ItemId = i.ItemId,
                Name = i.Name,
                Tag = i.Tag,
                TransmogrificationId = i.TransmogrificationId,
                Amount = i.Amount
            });

            // back in the bag, so off the market (it stayed listed as well, the goods twice)
            Remove(i);
        }

        public static DataModels.UserBankItem CreateBankItem(Guid userId, DataModels.InventoryItem item, long amount)
        {
            return new DataModels.UserBankItem
            {
                Id = Guid.NewGuid(),
                Amount = amount,
                Enchantment = item.Enchantment,
                Sockets = item.Sockets,
                Flags = item.Flags ?? 0,
                ItemId = item.ItemId,
                Name = item.Name,
                Soulbound = item.Soulbound,
                Tag = item.Tag,
                TransmogrificationId = item.TransmogrificationId,
                UserId = userId
            };
        }


        public void SendToStash(InventoryItem stack)
        {
            var character = GetCharacter(stack.CharacterId);
            if (character == null)
            {
                return;
            }

            var canBeStacked = PlayerInventory.CanBeStacked(stack);
            if (canBeStacked)
            {
                var bankItems = GetUserBankItems(character.UserId);
                var existing = bankItems.FirstOrDefault(x => PlayerInventory.CanBeStacked(x, stack));
                if (existing != null)
                {
                    existing.Amount += stack.Amount.GetValueOrDefault();
                    Remove(stack);
                    return;
                }
            }

            Add(CreateBankItem(character.UserId, stack, stack.Amount.GetValueOrDefault()));

            Remove(stack);
        }

        private void ConvertUserResources()
        {
            var resDrops = GetResourceItemDrops();
            var miningDrops = resDrops.Where(x => x.Skill == (int)RavenNest.Models.Skill.Mining).ToList();
            var farmingDrops = resDrops.Where(x => x.Skill == (int)RavenNest.Models.Skill.Farming).ToList();
            var fishingDrops = resDrops.Where(x => x.Skill == (int)RavenNest.Models.Skill.Fishing).ToList();
            var woodcuttingDrops = resDrops.Where(x => x.Skill == (int)RavenNest.Models.Skill.Woodcutting).ToList();
            var count = 0;

            foreach (var i in GetMarketItems(obsoleteItems.OreIngot.Id))
            {
                ReturnMarketplaceItem(i);
            }

            foreach (var i in GetMarketItems(obsoleteItems.WoodPlank.Id))
            {
                ReturnMarketplaceItem(i);
            }

            foreach (var user in this.users.Entities)
            {
                count++;
                if (user.Resources == null)
                    continue;

                var chars = GetCharactersByUserId(user.Id);

                var miningLevel = 1;
                var fishingLevel = 1;
                var farmingLevel = 1;
                var woodcuttingLevel = 1;

                // move items from marketplace into inventory

                foreach (var c in chars)
                {
                    ConvertItemResource(c, miningLevel, obsoleteItems.OreIngot.Id, miningDrops);
                    ConvertItemResource(c, woodcuttingLevel, obsoleteItems.WoodPlank.Id, woodcuttingDrops);

                    var skills = GetCharacterSkills(c.SkillsId);
                    miningLevel = Math.Max(skills.MiningLevel, miningLevel);
                    fishingLevel = Math.Max(skills.FishingLevel, fishingLevel);
                    farmingLevel = Math.Max(skills.FarmingLevel, farmingLevel);
                    woodcuttingLevel = Math.Max(skills.WoodcuttingLevel, woodcuttingLevel);
                }


                var resources = GetResources(user.Resources.Value);
                if (resources == null || (resources.Ore == 0 && resources.Wood == 0 && resources.Wheat == 0 && resources.Fish == 0))
                    continue;

                // Based on the drop levels and time for them to be dropped
                // calculate how much items to add to player's stash.

                ConvertResource(user, miningLevel, () => resources.Ore, value => resources.Ore = value, miningDrops);
                ConvertResource(user, farmingLevel, () => resources.Wheat, value => resources.Wheat = value, farmingDrops);
                ConvertResource(user, woodcuttingLevel, () => resources.Wood, value => resources.Wood = value, woodcuttingDrops);
                ConvertResource(user, fishingLevel, () => resources.Fish, value => resources.Fish = value, fishingDrops);
            }
        }

        private void ConvertItemResource(
            Character c,
            int level,
            Guid itemId,
            List<ResourceItemDrop> drops)
        {

            var ofType = GetInventoryItems(c.Id, itemId);
            if (ofType == null || ofType.Count == 0)
            {
                return;
            }

            // 1. move to stash.
            foreach (var v in ofType)
            {
                SendToStash(v);
            }

            // 2. load from stash
            var items = GetUserBankItems(c.UserId);
            var bankItemsOfType = items.AsList(x => x.ItemId == itemId);
            if (bankItemsOfType.Count == 0) return;
            var totalCount = bankItemsOfType.Sum(x => x.Amount);
            if (totalCount == 0) return;

            var seconds = totalCount * 50d; // these are worth 10x of ores/wood, so instead of * 5, we do * 50
            if (seconds > 0 && seconds < 10) seconds = 10;

            var validDrops = drops
                .Where(x => x.LevelRequirement <= level && x.Cooldown.HasValue && x.Cooldown.Value > 0)
                .OrderBy(x => x.Cooldown)
                .ToList();

            // Create a dictionary for easy lookup and modification
            var stashItems = new Dictionary<Guid, int>();

            // Calculate total cooldown for one complete cycle
            var totalCycleCooldown = validDrops.Sum(x => x.Cooldown.Value);

            // Calculate number of complete cycles
            var completeCycles = (int)(seconds / totalCycleCooldown);

            if (completeCycles > 0)
            {
                // Assign items for complete cycles
                foreach (var drop in validDrops)
                {
                    if (stashItems.ContainsKey(drop.ItemId))
                        stashItems[drop.ItemId] += completeCycles;
                    else
                        stashItems[drop.ItemId] = completeCycles;
                }

                seconds -= completeCycles * totalCycleCooldown;
            }

            // For remaining seconds, add items in sequence until the seconds run out.
            while (seconds > 0)
            {
                bool itemAdded = false;
                foreach (var drop in validDrops)
                {
                    if (seconds < drop.Cooldown.Value) continue;

                    if (stashItems.ContainsKey(drop.ItemId))
                        stashItems[drop.ItemId]++;
                    else
                        stashItems[drop.ItemId] = 1;

                    seconds -= drop.Cooldown.Value;
                    itemAdded = true;
                }

                // If we're unable to add any item in a full loop, then break out of the while loop
                if (!itemAdded) break;
            }

            // Now apply changes in one batch
            BatchUpdateStashItems(c.UserId, stashItems);

            // and delete the stash items
            foreach (var b in bankItemsOfType)
            {
                Remove(b);
            }
        }

        private void ConvertResource(
            User user,
            int level,
            Func<double> getValue,
            Action<double> setValue,
            List<ResourceItemDrop> drops)
        {
            var count = getValue();
            if (count == 0) return;

            var seconds = count * 5;
            if (seconds > 0 && seconds < 10) seconds = 10;

            var validDrops = drops
                .Where(x => x.LevelRequirement <= level && x.Cooldown.HasValue && x.Cooldown.Value > 0)
                .OrderBy(x => x.Cooldown)
                .ToList();

            // Create a dictionary for easy lookup and modification
            var stashItems = new Dictionary<Guid, int>();

            // Calculate total cooldown for one complete cycle
            var totalCycleCooldown = validDrops.Sum(x => x.Cooldown.Value);

            // Calculate number of complete cycles
            var completeCycles = (int)(seconds / totalCycleCooldown);

            if (completeCycles > 0)
            {
                // Assign items for complete cycles
                foreach (var drop in validDrops)
                {
                    if (stashItems.ContainsKey(drop.ItemId))
                        stashItems[drop.ItemId] += completeCycles;
                    else
                        stashItems[drop.ItemId] = completeCycles;
                }

                seconds -= completeCycles * totalCycleCooldown;
            }

            // For remaining seconds, add items in sequence until the seconds run out.
            while (seconds > 0)
            {
                bool itemAdded = false;
                foreach (var drop in validDrops)
                {
                    if (seconds < drop.Cooldown.Value) continue;

                    if (stashItems.ContainsKey(drop.ItemId))
                        stashItems[drop.ItemId]++;
                    else
                        stashItems[drop.ItemId] = 1;

                    seconds -= drop.Cooldown.Value;
                    itemAdded = true;
                }

                // If we're unable to add any item in a full loop, then break out of the while loop
                if (!itemAdded) break;
            }

            // Now apply changes in one batch
            BatchUpdateStashItems(user.Id, stashItems);

            setValue(0);
        }

        private void BatchUpdateStashItems(Guid userId, Dictionary<Guid, int> items)
        {
            foreach (var item in items)
            {
                var stashItem = GetStashItem(userId, item.Key);
                if (stashItem != null)
                    stashItem.Amount += item.Value;
                else
                    Add(new UserBankItem
                    {
                        Id = Guid.NewGuid(),
                        UserId = userId,
                        ItemId = item.Key,
                        Amount = item.Value
                    });
            }
        }

        public void FixVillageHouses()
        {
            int villagesFixed = 0;

            foreach (var entity in villages.Entities)
            {
                if (entity == null) continue;
                var houses = GetOrCreateVillageHouses(entity);
                if (houses.Count > 0 && houses.Count < 30 && houses.Any(x => x.Slot >= houses.Count))
                {
                    // adjust slot
                    for (var i = 0; i < houses.Count; ++i)
                    {
                        houses[i].Slot = i;
                    }

                    villagesFixed++;
                }
            }
            if (villagesFixed > 0)
                logger.LogError("[NOT ERROR] " + villagesFixed + " villages had bad house slot index. This has been fixed");
        }

        //public static volatile bool VillageExpMigrationCompleted = false;
        //private void FixVillageLevels()
        //{
        //    VillageExpMigrationCompleted = false;
        //    try
        //    {
        //        var maxExp = GameMath.ExperienceForLevel(GameMath.MaxVillageLevel);
        //        if (this.villages.Entities.All(x =>
        //            x.Experience < maxExp ||
        //            x.Level <= GameMath.MaxVillageLevel))
        //        {
        //            return;
        //        }

        //        foreach (var entity in this.villages.Entities)
        //        {
        //            var level = entity.Level;
        //            if (level > GameMath.MaxVillageLevel)
        //            {
        //                entity.Level = GameMath.MaxVillageLevel;
        //            }

        //            var nextLevel = level + 1;
        //            var expRatio = entity.Experience / GameMath.OldExperienceForLevel(nextLevel);
        //            if (expRatio > 1)
        //            {
        //                expRatio = 0.75;
        //            }

        //            var exp = Math.Truncate(GameMath.ExperienceForLevel(nextLevel) * expRatio);
        //            if (exp > maxExp)
        //            {
        //                exp = maxExp - 1L;
        //            }

        //            entity.Experience = (long)exp;
        //        }
        //    }
        //    finally
        //    {
        //        VillageExpMigrationCompleted = true;
        //    }
        //}


        public static int GetCombatLevel(DataModels.Skills skills)
        {
            return (int)(((skills.AttackLevel + skills.DefenseLevel + skills.HealthLevel + skills.StrengthLevel) / 4f) +
                   ((skills.RangedLevel + skills.MagicLevel + skills.HealingLevel) / 8f));
        }

        protected ItemDrop EnsureDrop(Item item, double dropRate, int tier = 0, int slayerLevelRequirement = 0)
        {
            return EnsureDrop(null, null, item, dropRate, dropRate, tier, slayerLevelRequirement);
        }

        protected ItemDrop EnsureDrop(Item item, double maxDrop, double minDrop, int tier = 0, int slayerLevelRequirement = 0)
        {
            return EnsureDrop(null, null, item, maxDrop, minDrop, tier, slayerLevelRequirement);
        }

        protected ItemDrop EnsureDrop(int? monthStart, int? monthsLength, Item item, double maxDrop, double minDrop, int tier = 0, int slayerLevelRequirement = 0)
        {
            if (item == null)
            {
                return null;
            }

            var existing = itemDrops[nameof(Item), item.Id].FirstOrDefault();
            if (existing != null)
            {
                if (existing.SlayerLevelRequirement != slayerLevelRequirement) existing.SlayerLevelRequirement = slayerLevelRequirement;
                if (existing.MaxDropRate != maxDrop) existing.MaxDropRate = maxDrop;
                if (existing.MinDropRate != minDrop) existing.MinDropRate = minDrop;
                if (existing.DropStartMonth != monthStart) existing.DropStartMonth = monthStart;
                if (existing.DropDurationMonths != monthsLength) existing.DropDurationMonths = monthsLength;
                if (existing.Tier != tier) existing.Tier = tier;
                return existing;
            }

            var drop = new ItemDrop
            {
                Id = Guid.NewGuid(),
                ItemId = item.Id,
                DropStartMonth = monthStart,
                DropDurationMonths = monthsLength,
                MinDropRate = minDrop,
                MaxDropRate = maxDrop,
                SlayerLevelRequirement = slayerLevelRequirement,
                Tier = tier,
                UniqueDrop = false
            };
            Add(drop);
            return drop;
        }

        private void MergeInventoryItems()
        {
            // Socketed gear is one of a kind (StackKey.IsStackable): merging it into a plain stack
            // of the same item lost its gems.
            bool CanMergeInvItem(InventoryItem i)
            {
                return !i.Equipped && string.IsNullOrEmpty(i.Enchantment) && string.IsNullOrEmpty(i.Tag) && i.TransmogrificationId == null && string.IsNullOrEmpty(i.Sockets);
            }

            bool CanMergeStashItem(UserBankItem i)
            {
                return string.IsNullOrEmpty(i.Enchantment) && string.IsNullOrEmpty(i.Tag) && i.TransmogrificationId == null && string.IsNullOrEmpty(i.Sockets);
            }

            // Merged by item and soulbound, never across them: a bound stack and a tradeable one of
            // the same item stay apart (StackKey). Each stack is first marked soulbound when its
            // item's definition is, so those stacks are all bound and still merge. Stacks merged
            // before soulbound was part of the key are left as they are.

            foreach (var ubi in this.userBankItems.Entities)
            {
                if (!ubi.Soulbound)
                {
                    // see if we should be soulbound or not.
                    var item = GetItem(ubi.ItemId);
                    if (item == null || !item.Soulbound) continue;
                    ubi.Soulbound = item.Soulbound;
                }
            }

            foreach (var u in this.users.Entities)
            {
                var items = GetUserBankItems(u.Id);
                var mergable = new Dictionary<(Guid, bool), DataModels.UserBankItem>();
                foreach (var item in items)
                {
                    if (!CanMergeStashItem(item))
                    {
                        continue;
                    }

                    if (mergable.TryGetValue((item.ItemId, item.Soulbound), out var other))
                    {
                        other.Amount += item.Amount;
                        item.Amount = 0;
                        Remove(item);
                    }
                    else
                    {
                        mergable[(item.ItemId, item.Soulbound)] = item;
                    }
                }
            }

            foreach (var c in this.characters.Entities)
            {
                var items = GetInventoryItems(c.Id);
                var mergable = new Dictionary<(Guid, bool), DataModels.InventoryItem>();

                // merge by name, this is when we renamed some items and they got a new ID

                foreach (var item in items)
                {
                    if (!item.Soulbound)
                    {
                        var i = GetItem(item.ItemId);
                        if (item.Soulbound != i.Soulbound)
                        {
                            item.Soulbound = i.Soulbound;
                        }
                    }

                    if (!CanMergeInvItem(item))
                    {
                        continue;
                    }

                    if (mergable.TryGetValue((item.ItemId, item.Soulbound), out var other))
                    {
                        other.Amount += item.Amount;
                        item.Amount = 0;
                        Remove(item);
                    }
                    else
                    {
                        mergable[(item.ItemId, item.Soulbound)] = item;
                    }
                }
            }
        }

        public void RemoveDanglingEntities()
        {
            // appearances

            foreach (var act in characterSessionActivities.Entities)
            {
                if (GetCharacter(act.CharacterId) == null)
                {
                    Remove(act);
                }
            }

            foreach (var appearance in syntyAppearances.Entities)
            {
                var match = false;
                foreach (var character in characters.Entities)
                {
                    if (character.SyntyAppearanceId == appearance.Id)
                    {
                        match = true;
                        break;
                    }
                }

                if (!match)
                {
                    Remove(appearance);
                }
            }

            foreach (var res in resources.Entities)
            {
                var match = false;
                foreach (var village in villages.Entities)
                {
                    if (village.ResourcesId == res.Id)
                    {
                        match = true;
                        break;
                    }
                }

                if (!match)
                {
                    Remove(res);
                }
            }
        }

        public List<List<User>> GetDuplicateUsers()
        {
            return users.Entities.GroupBy(u => u.UserName)
                .Where(group => group.Count() > 1)
                .Select(group => group.ToList())
                .ToList();
        }

        private User MergeUser(List<User> group)
        {
            // move everything over to one and the same user. Its okay if its the latest one,

            var targetUser = group.OrderByDescending(x =>
            {
                var chars = GetCharactersByUserId(x.Id);
                var total = chars.Count;
                foreach (var c in chars)
                {
                    total += GetInventoryItems(c.Id).Count;
                }
                return total;
            }).FirstOrDefault();

            var targetUserAccess = GetUserAccess(targetUser.Id);

            // with a target user, one more time we will go through all characters for all users in the group
            // we will end up with more than 3 characters, but its okay. We will remove empty ones later
            foreach (var user in group)
            {
                // no need to process the target user
                if (user.Id == targetUser.Id)
                {
                    continue;
                }

                if (user.PatreonTier > targetUser.PatreonTier)
                {
                    targetUser.PatreonTier = user.PatreonTier;
                    MergeUserPatreonData(targetUser, user);
                }

                if (string.IsNullOrEmpty(targetUser.PasswordHash) && !string.IsNullOrEmpty(user.PasswordHash))
                {
                    targetUser.PasswordHash = user.PasswordHash;
                }

                // All your characters are now mine!
                var characters = GetCharactersByUserId(user.Id);
                foreach (var c in characters)
                {
                    c.UserId = targetUser.Id;
                }

                // if we have user bank items, move them over.
                foreach (var item in GetUserBankItems(user.Id))
                {
                    item.UserId = targetUser.Id;
                }

                // since only twitch is currently being used AND we already generate these records. Remove them
                foreach (var ua in GetUserAccess(user.Id))
                {
                    Remove(ua);
                }

                // Remove all properties, the props we have are related to access tokens like pub-sub,
                // but that will be updated automatically as the user logs back in again using twitch
                foreach (var prop in GetUserProperties(user.Id))
                {
                    Remove(prop);
                }

                Remove(user);
            }

            return targetUser;
        }

        private void MergeUserPatreonData(User targetUser, User user)
        {
            var sourcePatreon = GetPatreonUser(user.Id);
            if (sourcePatreon == null)
            {
                return;
            }

            var targetPatreon = GetPatreonUser(targetUser.Id);
            if (targetPatreon == null)
            {
                sourcePatreon.UserId = targetUser.Id;
                return;
            }

            if (sourcePatreon.Updated > targetPatreon.Updated && sourcePatreon.Tier > targetPatreon.Tier)
            {
                targetPatreon.Tier = sourcePatreon.Tier;
                targetPatreon.Scope = sourcePatreon.Scope;
                targetPatreon.RefreshToken = sourcePatreon.RefreshToken;
                targetPatreon.TokenType = sourcePatreon.TokenType;
                targetPatreon.AccessToken = sourcePatreon.AccessToken;
                targetPatreon.Email = sourcePatreon.Email;
                targetPatreon.FullName = sourcePatreon.FullName;
                targetPatreon.FirstName = sourcePatreon.FirstName;
                targetPatreon.ExpiresIn = sourcePatreon.ExpiresIn;
            }

            Remove(sourcePatreon);
        }

        public Dictionary<string, object> GetUserSettings(Guid userId)
        {
            var props = GetUserProperties(userId);
            if (props == null)
            {
                return null;
            }

            var settings = new Dictionary<string, object>();
            foreach (var prop in props)
            {
                settings[prop.PropertyKey] = prop.Value;
            }

            // add platform identifiers
            var access = GetUserAccess(userId);
            foreach (var a in access)
            {
                settings[a.Platform.ToLower() + "_id"] = a.PlatformId;
                settings[a.Platform.ToLower() + "_name"] = a.PlatformUsername;
            }

            var user = GetUser(userId);
            if (user == null)
            {
                return null;
            }

            settings["is_admin"] = user.IsAdmin.GetValueOrDefault();
            settings["is_moderator"] = user.IsModerator.GetValueOrDefault();
            settings["ravenfall_id"] = user.Id;
            settings["ravenfall_name"] = user.UserName;
            return settings;
        }

        private void MigrateTwitchUserAccess()
        {
            logger.LogInformation($"Migrating old Twitch data to User Access.");

            // Kick logins stored with id 0 (Kick sends "user_id" and we read "id", 2026-12-19): every Kick login matched
            // them. Removed; the owner connects Kick again and gets the real id.
            var zeroKick = userAccess.Entities.Where(a =>
                    string.Equals(a.Platform, "kick", StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrWhiteSpace(a.PlatformId) || a.PlatformId.Trim() == "0"))
                .ToList();
            foreach (var a in zeroKick)
            {
                logger.LogError("Removing " + a.Platform + " login " + a.PlatformUsername + " with id '" + a.PlatformId + "' from user " + a.UserId + ".");
                userAccess.Remove(a);
            }

            // Accounts made from Kick (or Discord) had their platform id written to the old User.UserId field too, and this
            // turned it into a Twitch login with the Kick id. Those fake Twitch logins are removed: they showed as a
            // connected Twitch account and would stop a real one being connected.
            var fake = userAccess.Entities.Where(a =>
                    string.Equals(a.Platform, "twitch", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(a.PlatformId) &&
                    GetUserAccess(a.UserId).Any(o => o.Id != a.Id &&
                        !string.Equals(o.Platform, "twitch", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(o.PlatformId, a.PlatformId, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            foreach (var a in fake) Remove(a);
            if (fake.Count > 0) logger.LogInformation("Removed " + fake.Count + " Twitch logins that carried another platform's id.");

            foreach (var user in users.Entities)
            {
                UserAccess tua = GetUserAccess(user.Id, "twitch");
                // only accounts from before logins were kept: one that has a login already came from another platform
                if (tua == null && !string.IsNullOrEmpty(user.UserId) && !user.UserName.Contains("#") && GetUserAccess(user.Id).Count == 0)
                {
                    var now = DateTime.UtcNow;
                    tua = new UserAccess();
                    tua.Id = Guid.NewGuid();
                    tua.UserId = user.Id;
                    tua.Platform = "twitch";
                    tua.PlatformId = user.UserId;
                    tua.PlatformUsername = user.UserName;
                    tua.Updated = now;
                    tua.Created = now;
                    Add(tua);
                }

                if (!string.IsNullOrEmpty(user.UserId))
                {
                    user.UserId = null;
                }
            }
        }

        private void RemoveCharactersWithoutSkills()
        {
            foreach (var c in this.characters.Entities)
            {
                var skills = GetCharacterSkills(c.SkillsId);
                if (skills != null)
                {
                    continue;
                }

                // make sure inventory is empty too.
                var items = GetInventoryItems(c.Id);
                if (items.Count != 0)
                {
                    // Move all items to another character in the same account.
                    var otherCharacters = GetCharactersByUserId(c.UserId);
                    var targetCharacter = otherCharacters.OrderBy(x => x.CharacterIndex).FirstOrDefault(x => GetCharacterSkills(x.SkillsId) != null);
                    if (targetCharacter != null)
                    {
                        foreach (var item in items)
                        {
                            item.CharacterId = targetCharacter.Id;
                        }
                    }
                }

                RemoveCharacter(c);
            }
        }

        public void RemoveCharacter(Character c)
        {
            var items = GetInventoryItems(c.Id);
            if (items.Count > 0)
            {
                foreach (var item in items)
                {
                    SendToStash(item);
                }
            }

            var skills = GetCharacterSkills(c.SkillsId);
            if (skills != null)
            {
                Remove(skills);
            }

            var appearance = GetAppearance(c.SyntyAppearanceId);
            if (appearance != null)
            {
                Remove(appearance);
            }

            var statistics = GetStatistics(c.StatisticsId);
            if (statistics != null)
            {
                Remove(statistics);
            }

            var state = GetCharacterState(c.StateId);
            if (state != null)
            {
                Remove(state);
            }

            var invites = GetClanInvitesByCharacter(c.Id);
            foreach (var invite in invites)
            {
                if (invite != null)
                    Remove(invite);
            }

            Remove(c);
        }

        /// <summary>
        ///     Removes a deleted character for good once its hold is over: what it still had (only Legendaries, which
        ///     never go to the stash) and everything kept for it. Tower kill and rush records keep its name; achievements and a few small records stay behind unused (GameData has no removal for them).
        /// </summary>
        public void PurgeDeletedCharacter(Character c)
        {
            if (c == null || c.Deleted == null) return;
            foreach (var i in (GetAllPlayerItems(c.Id) ?? Array.Empty<InventoryItem>()).ToList()) Remove(i);
            foreach (var r in (GetCharacterSkillRecords(c.Id) ?? Array.Empty<CharacterSkillRecord>()).ToList()) Remove(r);
            foreach (var q in (GetCharacterQuests(c.Id) ?? Array.Empty<CharacterQuest>()).ToList()) Remove(q);
            foreach (var e in (GetCharacterStatusEffects(c.Id) ?? Array.Empty<CharacterStatusEffect>()).ToList()) Remove(e);
            var membership = GetClanMembership(c.Id);
            if (membership != null) Remove(membership);
            RemoveCharacter(c);
            CharacterHoldChanged();
        }

        private void EnsureCharacterSkillRecords()
        {
            logger.LogInformation($"Ensuring all characters have skill records.");
            var addedRecords = 0;

            // seem like top 1000 currently is as low as 89 (min level), keeping it at 75 here
            // will at least ensure that we don't build up too many Skill Records in the db, since these wont show up on the website anyway.

            var minSkillRecordLevel = 75;

            foreach (var c in this.characters.Entities)
            {
                var skills = GetCharacterSkills(c.SkillsId);
                if (skills == null)
                {
                    logger.LogError(c.Id + " - " + c.Name + " - " + c.Identifier + " does not have any skills! SkillsId: " + c.SkillsId);
                    continue;
                }

                var records = GetCharacterSkillRecords(c.Id);

                foreach (var skill in skills.GetSkills())
                {
                    var existingRecord = records?.FirstOrDefault(x => x.SkillIndex == skill.Index);

                    if (skill.Level < minSkillRecordLevel)
                    {
                        if (existingRecord != null)
                        {
                            // this is a shitty move, but it will save us space in the db.
                            // delete this.
                            Remove(existingRecord);
                        }

                        continue;
                    }

                    if (existingRecord == null)
                    {
                        var skillLevel = skill.Level;
                        if (skillLevel > GameMath.MaxLevel + 10 || skillLevel < 1) skillLevel = 1;
                        Add(new CharacterSkillRecord
                        {
                            CharacterId = c.Id,
                            Id = Guid.NewGuid(),
                            SkillExperience = skill.Experience,
                            SkillIndex = skill.Index,
                            SkillLevel = skillLevel,
                            SkillName = skill.Name,
                            DateReached = DateTime.UtcNow // since they didnt have one before, at least we can pretend it was added now.
                        });
                        addedRecords++;
                    }
                }
            }

            if (addedRecords > 0)
            {
                logger.LogError("(Not actual error) " + addedRecords + " character skill records added.");
            }
        }

        #endregion

        #region Data Transformations

        private double GetResourceCost(Item item)
        {
            var it = (ItemType)item.Type;
            var material = GetMaterial(item);

            if (item.Category == (int)ItemCategory.Resource && (it == ItemType.Cooking || it == ItemType.Alchemy || it == ItemType.Mining))
            {
                // ....
                if (material == ItemMaterial.None)
                {
                    // unidentified.
                    // should we go by level?
                    if (item.Name.StartsWith("Lionite"))
                    {
                        material = ItemMaterial.Lionsbane;
                    }

                    else if (item.Name.StartsWith("Ether "))
                    {
                        material = ItemMaterial.Ether;
                    }
                }
            }

            switch (material)
            {
                case ItemMaterial.Bronze: return 4;
                case ItemMaterial.Iron: return 14;
                case ItemMaterial.Steel: return 50;
                case ItemMaterial.Black: return 96;
                case ItemMaterial.Mithril: return 134;
                case ItemMaterial.Adamantite: return 187;
                case ItemMaterial.Rune: return 260;
                case ItemMaterial.Dragon: return 360;
                case ItemMaterial.Abraxas: return 500;
                case ItemMaterial.Phantom: return 700;
                case ItemMaterial.Lionsbane: return 980;
                case ItemMaterial.Ether: return 1370;
                case ItemMaterial.Ancient: return 1900;
                case ItemMaterial.Atlarus: return 2600;

                case ItemMaterial.ElderBronze: return 2650;
                case ItemMaterial.ElderIron: return 2900;
                case ItemMaterial.ElderSteel: return 3100;
                case ItemMaterial.ElderBlack: return 3400;
                case ItemMaterial.ElderMithril: return 3900;
                case ItemMaterial.ElderAdamantite: return 4400;
                case ItemMaterial.ElderRune: return 5500;
                case ItemMaterial.ElderDragon: return 6400;
                case ItemMaterial.ElderAbraxas: return 7400;
                case ItemMaterial.ElderPhantom: return 8500;
                case ItemMaterial.ElderLionsbane: return 9700;
                case ItemMaterial.ElderEther: return 10900;
                case ItemMaterial.ElderAncient: return 12000;
                case ItemMaterial.ElderAtlarus: return 14000;
            }

            // still 1? check drop level requirements and use that
            var drop = resourceItemDrops[nameof(Item), item.Id].FirstOrDefault();
            if (drop != null && drop.LevelRequirement > 0)
            {
                return drop.LevelRequirement;
            }

            // what about crafting level?
            var recipe = GetItemRecipeByItem(item.Id);
            if (recipe != null && recipe.RequiredLevel > 0)
            {
                return recipe.RequiredLevel;
            }

            return 1;
        }

        private ItemMaterial GetMaterialByName(string name)
        {
            var itemNameMaterial = "";
            if (name.EndsWith("Token"))
            {
                return ItemMaterial.None;
            }
            if (name.Contains(' '))
            {
                if (name.StartsWith("elder ", StringComparison.OrdinalIgnoreCase))
                {
                    var otherPart = name.Split(' ')[1];
                    if (Enum.TryParse<DataModels.ItemMaterial>("Elder" + otherPart, true, out var mat))
                        return mat;
                }

                itemNameMaterial = name.Split(' ')[0];
            }
            if (itemNameMaterial == "Ethereum")
            {
                return ItemMaterial.Ether;
            }
            if (itemNameMaterial.ToLower() == "lionite")
            {
                return ItemMaterial.Lionsbane;
            }

            if (itemNameMaterial.ToLower() == "abraxas")
            {
                return ItemMaterial.Abraxas;
            }

            if (!string.IsNullOrEmpty(itemNameMaterial))
            {
                // metals only: class gear's tier names are words that other items start with too (Celestial Logs)
                if (Enum.TryParse<ItemMaterial>(itemNameMaterial, true, out var res) && (int)res < (int)ItemMaterial.Apprentice)
                {
                    return res;
                }
            }

            return ItemMaterial.None;
        }

        private ItemMaterial GetMaterial(RavenNest.DataModels.Item item)
        {
            var mat = (ItemMaterial)item.Material;
            if (mat != ItemMaterial.None)
                return mat;

            if (item.Type == (int)ItemType.None || item.Material == (int)ItemMaterial.None)
            {
                var itemNameMaterial = "";
                if (item.Name.EndsWith("Token"))
                {
                    return ItemMaterial.None;
                }
                if (item.Name.Contains(' '))
                {
                    if (item.Name.StartsWith("elder ", StringComparison.OrdinalIgnoreCase))
                    {
                        var otherPart = item.Name.Split(' ')[1];
                        if (Enum.TryParse<DataModels.ItemMaterial>("Elder" + otherPart, true, out mat))
                            return mat;
                    }

                    itemNameMaterial = item.Name.Split(' ')[0];
                }
                if (itemNameMaterial == "Ethereum")
                {
                    return ItemMaterial.Ether;
                }
                if (itemNameMaterial.ToLower() == "lionite")
                {
                    return ItemMaterial.Lionsbane;
                }

                if (itemNameMaterial.ToLower() == "abraxas")
                {
                    return ItemMaterial.Abraxas;
                }

                if (!string.IsNullOrEmpty(itemNameMaterial) && item.Material == (int)ItemMaterial.None)
                {
                    if (Enum.TryParse<ItemMaterial>(itemNameMaterial, true, out var res) && (int)res < (int)ItemMaterial.Apprentice)
                    {
                        return res;
                    }
                }
            }
            return ItemMaterial.None;
        }

        private const long UncraftableGearCoinsPerStat = 110;

        /// <summary>The combat stats an item gives, summed; zero for anything that is not gear.</summary>
        private static long GearStats(Item item)
        {
            var category = (ItemCategory)item.Category;
            if (category != ItemCategory.Weapon && category != ItemCategory.Armor
                && category != ItemCategory.Ring && category != ItemCategory.Amulet)
            {
                return 0;
            }

            return (long)item.WeaponPower + item.WeaponAim + item.MagicPower + item.MagicAim
                + item.RangedPower + item.RangedAim + item.ArmorPower;
        }

        private static long RoundTo1000(long value)
        {
            if (value < 10000L) return value;
            return (value / 1000L) * 1000L;
        }

        private void ApplyVendorPrices()
        {
            const double resourceMargins = 1.05;
            //foreach (var item in items.Entities)
            //{
            //    if (item.Category != (int)ItemCategory.Resource)
            //    {
            //        continue;
            //    }

            //    var resourceCost = GetResourceCost(item);
            //    if (resourceCost > 1)
            //    {
            //        item.ShopSellPrice = (long)resourceCost;
            //    }
            //}

            foreach (var item in items.Entities)
            {
                // if items has crafting materials.
                // calculate vendor price based that.

                // a Legendary sells for a coin (GameData.Legendary): priced here every start, it flipped back and forth
                if (RavenNest.Combat.Legendary.IsLegendary(item.Id)) continue;

                if ((ItemCategory)item.Category == ItemCategory.Pet)
                {
                    item.ShopBuyPrice = 5000;
                    item.ShopSellPrice = 1000;
                    continue;
                }

                if (item.ShopSellPrice == 0)
                {
                    item.ShopSellPrice = 1; // minimum price.
                }

                //if (item.Category == (int)ItemCategory.Resource)
                //{
                //    continue;
                //}

                var recipe = GetItemRecipeByItem(item.Id);
                if (recipe == null)
                {
                    var resourceCost = GetResourceCost(item);
                    if (resourceCost > 1)
                    {
                        item.ShopSellPrice = (long)resourceCost;
                    }
                    else if (item.ShopSellPrice <= 1 && GearStats(item) > 0)
                    {
                        // Gear nobody can craft has no ingredients to be priced from, so it was left at
                        // the 1 coin minimum: Mages Ring III and IV, the slayer rings and amulets. Those
                        // are drops, and worth something. Priced like the gear that was priced by hand
                        // (Mages Ring II, Ghrims Stick, Pickle Rick: about 110 coins a stat point).
                        // Hats, masks and other event items have no stats, so they stay at 1 coin and
                        // out of the economy, as they were meant to.
                        item.ShopSellPrice = RoundTo1000(GearStats(item) * UncraftableGearCoinsPerStat);
                    }
                    continue;
                }

                var ingredients = GetRecipeIngredients(recipe.Id);
                var newPrice = 0L;
                foreach (var r in ingredients)
                {
                    var targetItem = GetItem(r.ItemId);
                    if (targetItem != null)
                    {

                        if (targetItem.ShopSellPrice > 1)
                        {
                            newPrice += (targetItem.ShopSellPrice * r.Amount);
                        }
                        else
                        {
                            newPrice += (long)(GetResourceCost(targetItem) * r.Amount);
                        }
                    }
                }
                item.ShopSellPrice = Math.Max(RoundTo1000((long)(recipe.RequiredLevel * resourceMargins)), RoundTo1000((long)(newPrice * resourceMargins)));
            }
        }

        public Item GetOrCreateItem(string name, ItemCategory category, ItemType type, params string[] nameLookup)
        {
            return GetOrCreateItem(items.Entities, name, category, type, nameLookup);
        }

        public Item GetOrCreateItem(IReadOnlyList<Item> items, string name, ItemCategory category, ItemType type, params string[] nameLookup)
        {
            return GetOrCreateItem(items, name, null, category, type, nameLookup);
        }

        /// <summary>
        ///     An item's name as it is stored: without apostrophes (EnsureItemNamesWithoutApostrophes takes them out at
        ///     every start).
        /// </summary>
        public static string ItemName(string name)
        {
            return string.IsNullOrEmpty(name) || name.IndexOf('\'') < 0 ? name : name.Replace("'", "");
        }

        /// <summary>Whether two names are the same item name: case and apostrophes do not count.</summary>
        public static bool IsItemName(string a, string b)
        {
            return string.Equals(ItemName(a), ItemName(b), StringComparison.OrdinalIgnoreCase);
        }

        public Item GetOrCreateItem(IReadOnlyList<Item> items, string name, string description, ItemCategory category, ItemType type, params string[] nameLookup)
        {
            // Asked for with an apostrophe, the item was made with it, renamed without it later in the same start, and
            // not found at the next one: one more "Woollys Bell" for every start. So the name is taken as it is stored.
            name = ItemName(name);

            var item = items.FirstOrDefault(x =>
            {
                if (IsItemName(x.Name, name)) return true;

                if (nameLookup != null && nameLookup.Length > 0)
                {
                    foreach (var nm in nameLookup)
                    {
                        if (IsItemName(x.Name, nm))
                            return true;
                    }
                }
                return false;
            });

            if (item != null)
            {
                var lastModified = DateTime.UtcNow;
                if (item.Level == 0)
                {
                    item.Level = 1;
                    item.Modified = lastModified;
                }
                if (item.Name != name)
                {
                    var path = GetImageFilePath(item.Name);
                    if (!string.IsNullOrEmpty(path))
                    {
                        var newPath = GetImageFilePath(name, false);
                        if (!File.Exists(newPath))
                        {
                            File.Move(path, newPath);
                        }
                    }

                    item.Name = name;
                    item.Modified = lastModified;
                }
                if (!string.IsNullOrEmpty(description) && item.Description != description)
                {
                    item.Description = description;
                    item.Modified = lastModified;
                }
                if (item.Category != (int)category)
                {
                    item.Category = (int)category;
                    item.Modified = lastModified;
                }
                if (item.Type != (int)type)
                {
                    item.Type = (int)type;
                    item.Modified = lastModified;
                }

                return item;
            }
            item = new Item
            {
                Id = Guid.NewGuid(),
                Name = name,
                Description = description,
                Category = (int)category,
                Type = (int)type,
                RequiredCraftingLevel = 1000,
                RequiredCookingLevel = 1000,
                Craftable = false,
                Level = 1
            };
            Add(item);
            return item;
        }

        private string GetImageFilePath(string itemName, bool mustExist = true)
        {
            var path = "/imgs/items/";
            if (!System.IO.Directory.Exists("/imgs/items/"))
                path = "wwwroot" + path;

            if (!string.IsNullOrEmpty(itemName))
            {
                var fileNamePath = Path.Combine(path, itemName.ToLower().Replace("'", "").Replace(' ', '-') + ".png");
                if (!mustExist || File.Exists(fileNamePath))
                {
                    return fileNamePath;
                }
            }

            return null;
        }

        public ItemStatusEffect GetOrCreateItemStatusEffect(IReadOnlyList<ItemStatusEffect> effects, Item item, StatusEffectType type, Island island, bool allowMultipleEffects = false)
        {
            return GetOrCreateItemStatusEffect(effects, item.Id, type, island, -1, 0, 0, allowMultipleEffects);
        }

        public ItemStatusEffect GetOrCreateItemStatusEffect(IReadOnlyList<ItemStatusEffect> effects, Item item, StatusEffectType type, float amountPercent, int minAmount, bool allowMultipleEffects = false)
        {
            return GetOrCreateItemStatusEffect(effects, item.Id, type, null, -1, amountPercent, minAmount, allowMultipleEffects);
        }

        public ItemStatusEffect GetOrCreateItemStatusEffect(IReadOnlyList<ItemStatusEffect> effects, Item item, StatusEffectType type, float duration, float amountPercent, int minAmount, bool allowMultipleEffects = false)
        {
            return GetOrCreateItemStatusEffect(effects, item.Id, type, null, duration, amountPercent, minAmount, allowMultipleEffects);
        }

        public ItemStatusEffect GetOrCreateItemStatusEffect(IReadOnlyList<ItemStatusEffect> effects,
            Guid itemId, StatusEffectType type, Island? island,
            float duration, float amountPercent, int minAmount,
            bool allowMultipleEffects = false)
        {
            var effect = effects.FirstOrDefault(x => x.ItemId == itemId && (!allowMultipleEffects || x.Type == type));
            if (effect != null)
            {
                if (effect.Amount != amountPercent)
                    effect.Amount = amountPercent;
                if (effect.Duration != duration)
                    effect.Duration = duration;
                if (effect.Type != type)
                    effect.Type = type;
                if (effect.MinAmount != minAmount)
                    effect.MinAmount = minAmount;
                if (effect.Island != island)
                    effect.Island = island;
                return effect;
            }

            effect = new ItemStatusEffect
            {
                Id = Guid.NewGuid(),
                Amount = amountPercent,
                MinAmount = minAmount,
                Island = island,
                Duration = duration,
                ItemId = itemId,
                Type = type
            };

            Add(effect);
            return effect;
        }

        public void EnsureItemStatusEffects(Item item, params StatusEffect[] effectsToAdd)
        {
            EnsureItemStatusEffects(item.Id, effectsToAdd);
        }

        public void EnsureItemStatusEffects(Guid itemId, params StatusEffect[] effectsToAdd)
        {
            var effects = itemStatusEffects[nameof(Item), itemId].ToList();
            if (effects.Count != effectsToAdd.Length)
            {
                foreach (var fx in effects) Remove(fx);
                foreach (var fx in effectsToAdd) Add(ItemEffect(itemId, fx));
                return;
            }

            for (var i = 0; i < effectsToAdd.Length; ++i)
            {
                var existing = effects[i];
                var fx = effectsToAdd[i];
                if (existing.Type != fx.Type)
                    existing.Type = fx.Type;
                if (existing.Amount != fx.Amount)
                    existing.Amount = fx.Amount;
                if (existing.MinAmount != fx.MinAmount)
                    existing.MinAmount = fx.MinAmount;
                if (existing.Duration != fx.Duration)
                    existing.Duration = fx.Duration;
            }
        }

        public StatusEffect Effect(StatusEffectType type, float amountPercent, int minAmount)
        {
            return Effect(type, -1, amountPercent, minAmount);
        }

        public StatusEffect Effect(StatusEffectType type, float duration, float amountPercent, int minAmount)
        {
            return new StatusEffect
            {
                Amount = amountPercent,
                Duration = duration,
                MinAmount = minAmount,
                Type = type
            };
        }

        private IReadOnlyList<ItemStatusEffect> ItemEffects(Guid itemId, params StatusEffect[] fx)
        {
            return fx.AsList(x => ItemEffect(itemId, x));
        }

        private ItemStatusEffect ItemEffect(Guid itemId, StatusEffect fx)
        {
            return new ItemStatusEffect
            {
                Amount = fx.Amount,
                Duration = fx.Duration,
                Id = Guid.NewGuid(),
                ItemId = itemId,
                MinAmount = fx.MinAmount,
                Type = fx.Type
            };
        }

        private void UpgradeItemsAndRemoveDrops(TypedItems typedItems, ObsoleteItems obsoleteItems)
        {
            // luckily, we only need to upgrade resource types and then remove any associated item drop.

            var lookup = new Dictionary<Guid, Item>();
            lookup[obsoleteItems.Lionite.Id] = typedItems.LioniteBar;
            lookup[obsoleteItems.Ethereum.Id] = typedItems.EthereumBar;
            //lookup[obsoleteItems.OreIngot.Id] = typedItems.IronBar;
            lookup[obsoleteItems.DragonScale.Id] = typedItems.DragonBar;
            lookup[obsoleteItems.IronNugget.Id] = typedItems.IronBar;
            lookup[obsoleteItems.SteelNugget.Id] = typedItems.SteelBar;
            lookup[obsoleteItems.MithrilNugget.Id] = typedItems.MithrilBar;
            lookup[obsoleteItems.AdamantiteNugget.Id] = typedItems.AdamantiteBar;
            lookup[obsoleteItems.RuneNugget.Id] = typedItems.RuneBar;
            lookup[obsoleteItems.PhantomCore.Id] = typedItems.PhantomBar;
            lookup[obsoleteItems.AbraxasSpirit.Id] = typedItems.AbraxasBar;
            lookup[obsoleteItems.AncientHeart.Id] = typedItems.AncientBar;
            lookup[obsoleteItems.AtlarusLight.Id] = typedItems.AtlarusBar;

            var drops = GetItemDrops();
            foreach (var drop in drops)
            {
                if (obsoleteItems.IsObsoleteItem(drop.ItemId))
                {
                    Remove(drop);
                }
            }

            var resDrops = GetResourceItemDrops();
            foreach (var drop in resDrops)
            {
                if (obsoleteItems.IsObsoleteItem(drop.ItemId))
                {
                    Remove(drop);
                }
            }

            //// we will just replace the item Ids directly.
            //// we have a post processing step later that merges all items.
            //foreach (var ubi in userBankItems.Entities)
            //{
            //    if (lookup.TryGetValue(ubi.ItemId, out var conv))
            //    {
            //        ubi.ItemId = conv.Id;
            //        ubi.Name = conv.Name;
            //    }
            //}

            //foreach(var ubi in marketItems.Entities)
            //{
            //    if (lookup.TryGetValue(ubi.ItemId, out var conv))
            //    {
            //        ubi.ItemId = conv.Id;
            //        ubi.Name = conv.Name;
            //    }
            //}

            //foreach (var ubi in inventoryItems.Entities)
            //{
            //    if (lookup.TryGetValue(ubi.ItemId, out var conv))
            //    {
            //        ubi.ItemId = conv.Id;
            //        ubi.Name = conv.Name;
            //    }
            //}
        }

        private void EnsureDropRate(int level, Item item, double cooldown, double dropChance, RavenNest.Models.Skill skill)
        {
            var existingDrop = resourceItemDrops[nameof(Item), item.Id].FirstOrDefault();
            if (existingDrop != null)
            {
                if (existingDrop.Cooldown != cooldown) existingDrop.Cooldown = cooldown;
                if (existingDrop.DropChance != dropChance) existingDrop.DropChance = dropChance;
                if (existingDrop.LevelRequirement != level) existingDrop.LevelRequirement = level;
                if (existingDrop.Skill != (int)skill) existingDrop.Skill = (int)skill;
                return;
            }

            item.Level = Math.Max(level, item.Level);
            Add(new ResourceItemDrop
            {
                DropChance = dropChance,
                ItemId = item.Id,
                ItemName = item.Name,
                LevelRequirement = level,
                Skill = (int)skill,
                Cooldown = cooldown,
                Id = Guid.NewGuid(),
            });
        }


        public ItemRecipe EnsureCookingRecipe(int levelRequirement, string name, string description, Item success, Item failed, double minSuccessRate, double maxSuccessRate, params Item[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Cooking, levelRequirement, 1, name, description, success, failed, minSuccessRate, maxSuccessRate, Ingredient.FromArray(ingredients));
        }
        public ItemRecipe EnsureCookingRecipeGuaranteed(int levelRequirement, Item success, params Ingredient[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Cooking, levelRequirement, 1, success.Name, success.Description, success, null, 1, 1, ingredients);
        }
        public ItemRecipe EnsureCookingRecipeGuaranteed(int levelRequirement, Item success, int amount, params Ingredient[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Cooking, levelRequirement, amount, success.Name, success.Description, success, null, 1, 1, ingredients);
        }
        public ItemRecipe EnsureCookingRecipeGuaranteed(int levelRequirement, int amount, string name, string description, Item success, params Item[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Cooking, levelRequirement, amount, name, description, success, null, 1, 1, Ingredient.FromArray(ingredients));
        }

        public ItemRecipe EnsureCookingRecipeGuaranteed(int levelRequirement, string name, string description, Item success, params Item[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Cooking, levelRequirement, 1, name, description, success, null, 1, 1, Ingredient.FromArray(ingredients));
        }

        public ItemRecipe EnsureCookingRecipe(int levelRequirement, Item success, Item failed, double minSuccessRate, double maxSuccessRate, params Item[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Cooking, levelRequirement, 1, null, null, success, failed, minSuccessRate, maxSuccessRate, Ingredient.FromArray(ingredients));
        }

        public ItemRecipe EnsureAlchemyRecipe(int levelRequirement, Item target, params Item[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Alchemy, levelRequirement, 1, null, null, target, null, 1, 1, Ingredient.FromArray(ingredients));
        }

        public ItemRecipe EnsureCraftingRecipe(int levelRequirement, Item target, params Item[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Crafting, levelRequirement, 1, null, null, target, null, 1, 1, Ingredient.FromArray(ingredients));
        }

        public ItemRecipe EnsureCraftingRecipe(int levelRequirement, Item target, params Ingredient[] ingredients)
        {
            return EnsureRecipe(RavenNest.Models.Skill.Crafting, levelRequirement, 1, null, null, target, null, 1, 1, ingredients);
        }

        public ItemRecipe EnsureRecipe(RavenNest.Models.Skill skill, int levelRequirement, int amount,
            string name, string description,
            Item target, Item failed, double minSuccessRate, double maxSuccessRate, params Ingredient[] ingredients)
        {
            var fixedSuccessRate = minSuccessRate == maxSuccessRate;
            var recipe = GetItemRecipeByItem(target.Id);
            if (recipe != null)
            {
                if (!string.IsNullOrEmpty(name) && name != recipe.Name) recipe.Name = name;
                if (!string.IsNullOrEmpty(description) && description != recipe.Description) recipe.Description = name;
                if (recipe.Amount != amount) recipe.Amount = amount;
                if (recipe.RequiredLevel != levelRequirement) recipe.RequiredLevel = levelRequirement;
                if (recipe.MinSuccessRate != minSuccessRate) recipe.MinSuccessRate = minSuccessRate;
                if (recipe.MaxSuccessRate != maxSuccessRate) recipe.MaxSuccessRate = maxSuccessRate;
                recipe.FixedSuccessRate = fixedSuccessRate;

                var existingIngredients = GetRecipeIngredients(recipe.Id);
                if (existingIngredients.Count != ingredients.Length || existingIngredients.Sum(x => x.Amount) != ingredients.Sum(x => x.Amount) || existingIngredients.Any(x => GetItem(x.ItemId) == null))
                {
                    // update requirements, easiest is to clear em out and add them again.
                    foreach (var i in existingIngredients) Remove(i);
                    foreach (var r in ingredients) AddRecipeIngredient(recipe, r);
                }
                if (levelRequirement != target.Level) target.Level = Math.Max(levelRequirement, target.Level);
                return recipe;
            }

            target.Level = Math.Max(levelRequirement, target.Level);

            // todo: check if we have the same ingredients, if not then clear out all ingredients and replace it with the ones provided.
            //       that way we can easily update things.

            recipe = new ItemRecipe
            {
                Id = Guid.NewGuid(),
                ItemId = target.Id,
                Name = target.Name,
                Description = target.Description,
                PreparationTime = 0,
                Amount = amount,
                FailedItemId = failed?.Id,
                RequiredLevel = levelRequirement,
                FixedSuccessRate = fixedSuccessRate,
                MaxSuccessRate = maxSuccessRate,
                MinSuccessRate = minSuccessRate,
                RequiredSkill = (int)skill,
            };

            if (!string.IsNullOrEmpty(name)) recipe.Name = name;
            if (!string.IsNullOrEmpty(description)) recipe.Description = name;

            Add(recipe);

            foreach (var r in ingredients) AddRecipeIngredient(recipe, r);

            return recipe;
        }

        private void AddRecipeIngredient(ItemRecipe recipe, Ingredient r)
        {
            Add(new ItemRecipeIngredient
            {
                Id = Guid.NewGuid(),
                Amount = r.Amount,
                RecipeId = recipe.Id,
                ItemId = r.Item.Id
            });
        }

        private void EnsureCraftingRequirements(EntitySet<Item> items)
        {
            //return;

            // ensure we have all base items
            var knownItems = GetKnownItems();

            // rename known 2h staff to Staff

            foreach (var item in inventoryItems.Entities)
            {
                if (item.Name != null && item.Name.Contains("2H Staff"))
                {
                    item.Name = item.Name.Replace("2H Staff", "Staff");
                }
            }

            foreach (var item in userBankItems.Entities)
            {
                if (item.Name != null && item.Name.Contains("2H Staff"))
                {
                    item.Name = item.Name.Replace("2H Staff", "Staff");
                }
            }
        }

        private void AddOrReplace(IReadOnlyList<ItemCraftingRequirement> requirements, ItemCraftingRequirement itemCraftingRequirement)
        {
            var existing = requirements.FirstOrDefault(x => x.ResourceItemId == itemCraftingRequirement.ResourceItemId);
            if (existing != null)
            {
                if (existing.Amount != itemCraftingRequirement.Amount)
                    existing.Amount = itemCraftingRequirement.Amount;

                return;
            }

            Add(itemCraftingRequirement);
        }

        private void EnsureExpMultipliersWithinBounds(EntitySet<ExpMultiplierEvent> expMultiplierEvents)
        {
            foreach (var multi in expMultiplierEvents.Entities)
            {
                if (multi.StartedByPlayer)
                {
                    if (multi.Multiplier > SessionManager.MaxPlayerExpMultiplier)
                    {
                        multi.Multiplier = SessionManager.MaxPlayerExpMultiplier;
                    }

                    var runTime = multi.EndTime - multi.StartTime;
                    var maxRunTime = TimeSpan.FromMinutes(SessionManager.ExpMultiplierStartTimeMinutes + (SessionManager.MaxPlayerExpMultiplier * SessionManager.ExpMultiplierMinutesPerScroll));
                    if (runTime > maxRunTime)
                    {
                        multi.EndTime = multi.StartTime.Add(runTime);
                    }
                }
            }
        }

        /// <summary>
        ///     Splits the old stubble colour into stubble and scars, once per look (v0.9.6).
        /// </summary>
        /// <remarks>
        ///     Synty's face art paints the scars with the colour its shader calls stubble, and the jaw shadow with
        ///     the one it calls scar, which was a fixed colour in the material. So the stubble colour a player
        ///     picked has been colouring their scars all along. The game now gives each colour to what it says;
        ///     to keep every character looking the same, the old stubble colour becomes the scar colour and the
        ///     stubble starts as the material's fixed colour.
        /// </remarks>
        private void EnsureStubbleAndScars()
        {
            foreach (var appearance in syntyAppearances.Entities)
            {
                if (appearance.ScarColor != null) continue;
                appearance.ScarColor = string.IsNullOrEmpty(appearance.StubbleColor) ? appearance.SkinColor : appearance.StubbleColor;
                appearance.StubbleColor = RavenNest.Models.SyntyAppearance.DefaultStubbleColor;
            }
        }

        private void EnsureClanLevels(EntitySet<Clan> clans)
        {
            foreach (var clan in clans.Entities)
            {
                if (clan.Level == 0)
                    clan.Level = 1;
            }
        }

        /// <summary>
        ///     Gives every rank of every clan a bank allowance if it has none.
        /// </summary>
        /// <remarks>
        ///     Same shape as the other passes here: fill in what is missing, never touch what is
        ///     already there. A clan that has configured its limits keeps them, and a clan created
        ///     before the bank existed gets sensible ones without an owner having to find a settings
        ///     page before the feature does anything.
        ///
        ///     <para>
        ///     Ranks are read per clan rather than assumed, because a clan can add its own, and a
        ///     rank with no row would otherwise be silently unable to withdraw with no way to see
        ///     why.
        ///     </para>
        /// </remarks>
        private void EnsureClanBankLimits(EntitySet<Clan> clans)
        {
            var added = 0;
            var levels = new HashSet<int>();

            foreach (var clan in clans.Entities)
            {
                // Levels rather than roles, and collected before adding anything. Two ranks in one
                // clan may sit at the same level, since creating a rank only checks that the name
                // is free, and the allowance is keyed by level. Seeding per rank would write the
                // same (clan, level) twice, which the unique index on that pair refuses at the next
                // save rather than at the moment it happened.
                levels.Clear();

                foreach (var limit in clanBankLimits[nameof(Clan), clan.Id])
                {
                    levels.Add(limit.RoleLevel);
                }

                foreach (var role in clanRoles[nameof(Clan), clan.Id])
                {
                    if (!levels.Add(role.Level)) continue;

                    Add(ClanBankDefaults.For(clan.Id, role.Level));
                    added++;
                }
            }

            if (added > 0)
            {
                logger.LogInformation("Gave " + added + " clan rank(s) a default bank allowance.");
            }
        }

        /// <summary>
        ///     Gives ranks written before the clan bank existed the same bank permission a new
        ///     clan's ranks get.
        /// </summary>
        /// <remarks>
        ///     Permissions are a positional string, and every row already stored was written against
        ///     the thirteen that existed at the time. Parse reads a missing position as not granted,
        ///     which is the right reading but leaves every existing clan unable to open its own bank
        ///     until an owner goes and ticks a box, for a permission they never chose not to have.
        ///
        ///     <para>
        ///     This appends only. The thirteen characters already there are left byte for byte
        ///     alone, so nothing anybody configured can be changed by it, and a row that has already
        ///     been extended is skipped. Regenerating the whole string from a parse would be the
        ///     obvious alternative and is a much larger promise: it would rewrite every permission
        ///     of every rank of every clan on the strength of Parse and Generate agreeing exactly.
        ///     </para>
        /// </remarks>
        private void EnsureClanBankPermission()
        {
            const int bankPosition = 13;
            var updated = 0;

            foreach (var permissions in clanRolePermissions.Entities)
            {
                var current = permissions.Permissions ?? "";
                if (current.Length > bankPosition) continue;

                var role = GetClanRole(permissions.ClanRoleId);
                if (role == null) continue;

                // Same rule a new clan gets: everybody but Inactive may see the bank and deposit.
                // Whether they can take anything out is the rank's daily allowance, not this.
                var granted = role.Level > 0 ? "1" : "0";

                permissions.Permissions = current.PadRight(bankPosition, '0') + granted;
                updated++;
            }

            if (updated > 0)
            {
                logger.LogInformation("Extended " + updated + " clan rank permission row(s) with the bank permission.");
            }
        }

        private void MergeClans()
        {
            var toRemove = new List<Clan>();
            foreach (var u in users.Entities)
            {
                var userClans = clans[nameof(User), u.Id]; //get list of clans on that this user is in

                if (userClans.Count > 1) //If this user is in more than one clan
                {
                    var highestClanLevelFirst = userClans.OrderByDescending(x => x.Level).ToArray(); //Order Clan By Highest level
                    var clanToKeep = highestClanLevelFirst[0]; //Keeping the highest rank
                    var clanToKeepMembership = GetClanMemberships(clanToKeep.Id).ToDictionary(x => x.CharacterId); //Abby: Get list CharacterClan on clan to keep id

                    var availableClanRoles = GetClanRoles(clanToKeep.Id);

                    var expToAdd = 0d;
                    // calculate the total amount of exp needed to be added as we merge.
                    // and update clan references between users                    

                    for (var i = 1; i < highestClanLevelFirst.Length; ++i) //skip first element, loop each clan
                    {
                        var clan = highestClanLevelFirst[i]; //this clan

                        var memberships = GetClanMemberships(clan.Id).ToDictionary(x => x.CharacterId); //Get List of members
                        foreach (var membershipKeyValue in memberships)
                        {
                            var value = membershipKeyValue.Value;
                            if (clanToKeepMembership.TryGetValue(membershipKeyValue.Key, out var membershipToKeep))
                            {
                                if (membershipToKeep.ClanRoleId == value.ClanRoleId)
                                {
                                    // remove this one and continue. since we already have the same member of same role.
                                    Remove(value);
                                    continue;
                                }

                                // we have the same member, but the role is different. 
                                var roleA = GetClanRole(membershipToKeep.ClanRoleId);
                                var roleB = GetClanRole(value.ClanRoleId);

                                // take the highest ranked one and then remove the membership.
                                if (roleA.Level < roleB.Level)
                                {
                                    var matchingRole = availableClanRoles.FirstOrDefault(x => x.Level == roleB.Level);
                                    if (matchingRole != null)
                                        membershipToKeep.ClanRoleId = matchingRole.Id;
                                }

                                Remove(value);
                            }
                            else
                            {
                                membershipKeyValue.Value.ClanId = clanToKeep.Id;
                                var roleB = GetClanRole(value.ClanRoleId);
                                var matchingRole = availableClanRoles.FirstOrDefault(x => x.Level == roleB.Level);

                                // take give the clan role of same level or lower level if non matching exists.
                                membershipToKeep.ClanRoleId = matchingRole != null ? matchingRole.Id : availableClanRoles.OrderByDescending(x => x.Level).FirstOrDefault(x => x.Level <= roleB.Level).Id;
                            }
                        }

                        expToAdd += clan.Experience;

                        for (var lv = 1; lv < clan.Level; lv++)
                        {
                            expToAdd += GameMath.ExperienceForLevel(lv + 1);
                        }

                        toRemove.Add(clan);
                        // ignore clan skills as we don't have it available just yet.
                        // ...
                    }

                    // apply the exp
                    clanToKeep.Experience += expToAdd;

                    var nextLevel = GameMath.ExperienceForLevel(clanToKeep.Level + 1);
                    var oldLevel = clanToKeep.Level;

                    while (clanToKeep.Experience >= nextLevel)
                    {
                        clanToKeep.Experience -= nextLevel;
                        ++clanToKeep.Level;
                        nextLevel = GameMath.ExperienceForLevel(clanToKeep.Level + 1);
                    }
                }
            }

            foreach (var r in toRemove)
            {
                Remove(r);
            }

            logger.LogInformation(toRemove.Count + " clans was merged.");
        }

        private void RemoveDuplicatedClanMembers()
        {
            var memberToRemove = new List<CharacterClanMembership>();
            foreach (var clan in clans.Entities)
            {
                var clanMemberships = GetClanMemberships(clan.Id);

                foreach (var group in clanMemberships.Select(x => new { Member = x, Role = GetClanRole(x.ClanRoleId) }).GroupBy(x => x.Member.CharacterId))
                {
                    var duplicates = group.OrderByDescending(x => x.Role.Level).ToArray();
                    if (duplicates.Length == 1) continue;

                    // remove the rest of the memberships as they are lower or same level but with same character.
                    for (var i = 1; i < duplicates.Length; i++)
                    {
                        Remove(duplicates[i].Member);
                    }
                }
            }
        }

        private void MergeLoyaltyData(EntitySet<UserLoyalty> loyalty)
        {
            var toRemove = new List<UserLoyalty>();
            foreach (var u in users.Entities)
            {
                try
                {
                    var userLoyalties = loyalty[nameof(User), u.Id].GroupBy(x => x.StreamerUserId).ToList();
                    foreach (var l in userLoyalties)
                    {
                        if (l.Count() > 1)
                        {
                            var highestLevel = l.OrderByDescending(x => x.Level).FirstOrDefault();
                            if (highestLevel == null)
                            {
                                continue; // shouldnt happen..
                            }

                            if (!TimeSpan.TryParse(highestLevel.Playtime, out var highestPlayTime))
                            {
                                highestPlayTime = TimeSpan.MinValue;
                            }

                            foreach (var lu in l)
                            {
                                if (lu.Id == highestLevel.Id)
                                {
                                    continue;
                                }

                                if (TimeSpan.TryParse(lu.Playtime, out var playTime) && playTime > highestPlayTime)
                                {
                                    highestLevel.Playtime = lu.Playtime;
                                }

                                if (lu.Points > 0)
                                {
                                    highestLevel.Points += lu.Points;
                                }
                                if (lu.CheeredBits > 0)
                                {
                                    highestLevel.CheeredBits += lu.CheeredBits;
                                }
                                if (lu.GiftedSubs > 0)
                                {
                                    highestLevel.GiftedSubs += lu.GiftedSubs;
                                }
                                if (lu.IsSubscriber)
                                {
                                    highestLevel.IsSubscriber = true;
                                }

                                toRemove.Add(lu);
                            }
                        }
                    }
                }
                catch (Exception exc)
                {
                    logger.LogError(exc.ToString());
                }
            }

            foreach (var tr in toRemove)
            {
                Remove(tr);
            }

            if (toRemove.Count > 0)
            {
                logger.LogError("(Not actual error) Merged " + toRemove.Count + " duplicated loyalty record(s).");
            }
        }

        private void ProcessInventoryItems(EntitySet<InventoryItem> inventoryItems)
        {
            var toRemove = new List<InventoryItem>();
            foreach (var ii in inventoryItems.Entities)
            {
                var c = GetCharacter(ii.CharacterId);
                if (ii.Amount <= 0 || c == null)
                {
                    toRemove.Add(ii);
                    continue;
                }
            }

            foreach (var bad in toRemove)
            {
                Remove(bad);
            }

            if (toRemove.Count > 0)
            {
                logger.LogError("(Not actual error) Remove " + toRemove.Count + " inventory items of characters that dont exist. Most likely item reached 0 in stack size but was never removed, this can happen if ID of the stack has changed.");
            }
        }

        /// <summary>
        ///     Remove a character and any of its assocciated entries such as Resources, Inventory Items, Clan Details, Statistics, Etc.
        /// </summary>
        /// <param name="c"></param>
        private void CascadeRemoveCharacter(Character c)
        {
            var s = GetCharacterSkills(c.SkillsId);
            if (s != null)
            {
                Remove(s);
            }

            var invItems = GetInventoryItems(c.Id);
            foreach (var invItem in invItems)
            {
                Remove(invItem);
            }

            var marketItems = GetMarketItems();
            foreach (var item in marketItems)
            {
                if (item.SellerCharacterId == c.Id)
                {
                    Remove(item);
                }
            }

            var records = GetCharacterSkillRecords(c.Id);
            foreach (var r in records)
            {
                Remove(r);
            }

            var statistics = GetStatistics(c.StatisticsId);
            if (statistics != null)
            {
                Remove(statistics);
            }

            var mem = GetClanMembership(c.Id);
            if (mem != null)
            {
                Remove(mem);
            }

            var invites = GetClanInvitesByCharacter(c.Id);
            if (invites != null && invites.Count > 0)
            {
                foreach (var i in invites)
                    Remove(i);
            }
        }

        private void RemoveCharacterIfEmpty(Character c)
        {
            var s = GetCharacterSkills(c.SkillsId);
            if (s == null || s.GetSkills().All(x => x.Level == 1 || (x.Name == "Health" && x.Level == 10)))
            {
                var items = GetInventoryItems(c.Id);
                if (items != null && items.Count > 0)
                {
                    return;
                }

                if (s != null)
                {
                    Remove(s);
                }

                var records = GetCharacterSkillRecords(c.Id);
                foreach (var r in records)
                {
                    Remove(r);
                }

                var statistics = GetStatistics(c.StatisticsId);
                if (statistics != null)
                {
                    Remove(statistics);
                }

                var mem = GetClanMembership(c.Id);
                if (mem != null)
                {
                    Remove(mem);
                }

                var invites = GetClanInvitesByCharacter(c.Id);
                if (invites != null && invites.Count > 0)
                {
                    foreach (var i in invites)
                        Remove(i);
                }
            }
        }

        private void RemoveEmptyPlayers()
        {
            var now = DateTime.UtcNow;
            List<Character> characterToRemove = new();
            List<CharacterSkillRecord> recordsToRemove = new();
            // check if we have character skill records that no longer has a character :o

            foreach (var s in this.characterSkillRecords.Entities)
            {
                if (!this.characters.Contains(s.CharacterId))
                {
                    recordsToRemove.Add(s);
                }
            }

            foreach (var c in this.characters.Entities)
            {
                if (c.LastUsed == null || (now - c.LastUsed) >= TimeSpan.FromDays(365 / 2))
                {
                    // check if the player has any data associated with it. Inventory Items
                    // Skills, etc.

                    var chars = GetCharactersByUserId(c.UserId);

                    // if chars == null, user does not exist anymore.
                    if (chars != null && chars.Count > 1)
                    {
                        continue;
                    }

                    var s = GetCharacterSkills(c.SkillsId);
                    if (s == null || s.GetSkills().All(x => x.Level == 1 || (x.Name == "Health" && x.Level == 10)))
                    {
                        var items = GetInventoryItems(c.Id);
                        if (items != null && items.Count > 0)
                        {
                            continue;
                        }

                        characterToRemove.Add(c);

                        if (s != null)
                        {
                            Remove(s);
                        }

                        var records = GetCharacterSkillRecords(c.Id);
                        foreach (var r in records)
                        {
                            Remove(r);
                        }

                        var statistics = GetStatistics(c.StatisticsId);
                        if (statistics != null)
                        {
                            Remove(statistics);
                        }

                        var mem = GetClanMembership(c.Id);
                        if (mem != null)
                        {
                            Remove(mem);
                        }

                        var invites = GetClanInvitesByCharacter(c.Id);
                        if (invites != null && invites.Count > 0)
                        {
                            foreach (var i in invites)
                                Remove(i);
                        }
                    }
                }
            }

            var str = new StringBuilder();
            var removedUserCount = 0;
            foreach (var c in characterToRemove)
            {
                Remove(c);

                str.AppendLine("c\t" + c.Id + "\t" + c.Name);

                var user = GetUser(c.UserId);
                // just in case, we will do another check.

                if (user != null)
                {
                    if (GetCharactersByUserId(c.UserId)?.Count > 1)
                    {
                        continue;
                    }

                    ++removedUserCount;

                    Remove(user);
                    str.AppendLine("u\t" + user.Id + "\t" + user.UserName);
                }
            }

            foreach (var r in recordsToRemove)
            {
                Remove(r);
            }

            if (characterToRemove.Count > 0)
            {
                logger.LogError("(Not actual error) Remove " + characterToRemove.Count + " characters and " + removedUserCount + " users removed as they have starting stats, no items and not played for over 6 months.");
                try
                {
                    var dt = DateTime.UtcNow;
                    string GeneratedFileStorage = "GeneratedData";
                    var fileName = $"removed__{dt:yyyy-MM-dd_hhMMss}.txt";

                    var fullPathToFile = System.IO.Path.Combine(GeneratedFileStorage, fileName);
                    System.IO.File.WriteAllText(fullPathToFile, str.ToString());
                }
                catch { }
            }
        }

        private void RemoveBadUsers(EntitySet<User> users)
        {
            var toRemove = new List<User>();
            foreach (var user in users.Entities)
            {
                if (string.IsNullOrEmpty(user.UserName) || (!string.IsNullOrEmpty(user.UserId) && Guid.TryParse(user.UserId, out _)))
                {
                    toRemove.Add(user);
                }
            }

            foreach (var badUser in toRemove)
            {
                Remove(badUser);
            }

            if (toRemove.Count > 0)
            {
                logger.LogError("Removed " + toRemove.Count + " users without username or users with twitch user id being a guid.");
            }
        }

        private bool InvokeIfSettingsMatch(string name, Func<ServerSettings, bool> check, Action invoke, Func<ServerSettings, string> onSuccess, Func<ServerSettings, string> onFail)
        {
            var settings = GetOrCreateServerSettings(name);
            if (check(settings))
            {
                try
                {
                    invoke();
                    onSuccess(settings);
                    return true;
                }
                catch
                {
                    onFail(settings);
                }
            }

            return false;
        }

        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ItemStatusEffect> GetItemStatusEffects(Guid itemId)
        {
            return itemStatusEffects[nameof(Item), itemId];
        }

        #region Add Methods

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ItemStatusEffect statusEffect) => Update(() => itemStatusEffects.Add(statusEffect));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterStatusEffect statusEffect) => Update(() => characterStatusEffects.Add(statusEffect));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ItemRecipe item) => Update(() => itemRecipes.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ItemRecipeIngredient item) => Update(() => itemRecipeIngredients.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ServerSettings item) => Update(() => serverSettings.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VendorItem item) => Update(() => vendorItems.Add(item));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(DailyAggregatedMarketplaceData item) => Update(() => dailyAggregatedMarketplaceData.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(DailyAggregatedEconomyReport item) => Update(() => dailyAggregatedEconomyReport.Add(item));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VendorTransaction item) => Update(() => vendorTransaction.Add(item));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserAccess item) => Update(() => userAccess.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterClanSkillCooldown item) => Update(() => characterClanSkillCooldown.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanRolePermissions item) => Update(() => clanRolePermissions.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ResourceItemDrop item) => Update(() => resourceItemDrops.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Pet item) => Update(() => pets.Add(item));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterSkillRecord item) => Update(() => characterSkillRecords.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ItemAttribute item) => Update(() => itemAttributes.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Agreements item) => Update(() => agreements.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserBankItem item) => Update(() => userBankItems.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanBankItem item) => Update(() => clanBankItems.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanBankLog item) => Update(() => clanBankLog.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamerShopListing item) => Update(() => streamerShopListings.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamerShopTransaction item) => Update(() => streamerShopTransactions.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanImage item) => Update(() => clanImages.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanBankWithdrawalLimit item) => Update(() => clanBankLimits.Add(item));
        public AddEntityResult Add(ClanJoinRequest item) => Update(() => clanJoinRequests.Add(item));
        public AddEntityResult Add(ClanPageSettings item) => Update(() => clanPageSettings.Add(item));
        public AddEntityResult Add(CharacterSkillBuild item) => Update(() => characterSkillBuilds.Add(item));
        public AddEntityResult Add(StreamTower item) => Update(() => streamTowers.Add(item));
        public AddEntityResult Add(TowerClear item) => Update(() => towerClears.Add(item));
        public AddEntityResult Add(TowerClimber item) => Update(() => towerClimbers.Add(item));
        public AddEntityResult Add(TowerClearFighter item) => Update(() => towerClearFighters.Add(item));
        public AddEntityResult Add(PatreonSupporter item) => Update(() => patreonSupporters.Add(item));
        public AddEntityResult Add(CharacterLegendary item) => Update(() => characterLegendaries.Add(item));
        public AddEntityResult Add(LegendaryFind item) => Update(() => legendaryFinds.Add(item));
        public AddEntityResult Add(ClanPost item) => Update(() => clanPosts.Add(item));
        public AddEntityResult Add(ClanPostReport item) => Update(() => clanPostReports.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(RedeemableItem item) => Update(() => redeemableItems.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserNotification entity) => Update(() => notifications.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanSkill entity) => Update(() => clanSkills.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(MarketItemTransaction entity) => Update(() => marketTransactions.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterClanInvite entity) => Update(() => this.clanInvites.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Clan entity) => Update(() => this.clans.Add(entity));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClanRole entity) => Update(() => this.clanRoles.Add(entity));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterClanMembership entity) => Update(() => this.clanMemberships.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserLoyalty loyalty) => Update(() => this.loyalty.Add(loyalty));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserLoyaltyRank loyaltyRank) => Update(() => loyaltyRanks.Add(loyaltyRank));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserLoyaltyReward loyaltyRankReward) => Update(() => loyaltyRewards.Add(loyaltyRankReward));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(UserPatreon ev) => Update(() => patreons.Add(ev));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ExpMultiplierEvent ev) => Update(() => expMultiplierEvents.Add(ev));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterSessionActivity ev) => Update(() => characterSessionActivities.Add(ev));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ItemCraftingRequirement entity) => Update(() => itemCraftingRequirements.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageHouse house) => Update(() => villageHouses.Add(house));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Village entity) => Update(() => villages.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Item entity) => Update(() => items.Add(entity));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ItemDrop entity)
        {
            if (entity == null) return AddEntityResult.Error;
            return Update(() => itemDrops.Add(entity));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterState entity) => Update(() => characterStates.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(SyntyAppearance entity) => Update(() => syntyAppearances.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Statistics entity) => Update(() => statistics.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Skills entity) => Update(() => characterSkills.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Resources entity) => Update(() => resources.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(Character entity) => Update(() => characters.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(User entity) => Update(() => users.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(InventoryItem entity) => Update(() => inventoryItems.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(GameSession entity) => Update(() => gameSessions.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(MarketItem entity) => Update(() => marketItems.Add(entity));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(GameEvent entity) => gameEvents.Add(entity);//Update(() => gameEvents.Add(entity));

        public static GameSession CreateSession(Guid userId)
        {
            return new GameSession
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Revision = 0,
                Started = DateTime.UtcNow,
                Status = (int)SessionStatus.Active
            };
        }

        public static GameSession CreateSession(Guid userId, Guid sessionId)
        {
            return new GameSession
            {
                Id = sessionId,
                UserId = userId,
                Revision = 0,
                Started = DateTime.UtcNow,
                Status = (int)SessionStatus.Active
            };
        }

        public GameEvent CreateSessionEvent<T>(RavenNest.Models.GameEventType type, Guid sessionId, T data)
        {
            var session = GetSession(sessionId, false);
            if (session == null)
            {
                return null;
            }
            return CreateSessionEvent(type, session, data);
        }


        public GameEvent CreateSessionEvent<T>(RavenNest.Models.GameEventType type, GameSession session, T data)
        {
            session.Updated = DateTime.UtcNow;
            var ev = new GameEvent
            {
                Id = Guid.NewGuid(),
                GameSessionId = session.Id,
                UserId = session.UserId,
                Type = (int)type,
                Revision = GetNextGameEventRevision(session.Id),
                Data = MessagePackSerializer.Serialize(data, MessagePack.Resolvers.ContractlessStandardResolver.Options)//JSON.Stringify(data)
            };
            return ev;
        }
        #endregion

        #region Get Entities

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Village GetOrCreateVillageBySession(GameSession session)
        {
            var village = GetVillageBySession(session);
            if (village == null)
            {
                village = CreateVillage(session.UserId);
            }

            return village;
        }

        public Village CreateVillage(Guid userId)
        {
            var user = GetUser(userId);
            if (user == null)
            {
                return null;
            }

            var villageResources = new Resources()
            {
                Id = Guid.NewGuid()
            };

            Add(villageResources);

            // An administrator starts at level 30 so there are houses to test against. The level
            // was being assigned ExperienceForLevel(30) rather than 30, so those rows held a
            // village level in the tens of thousands: past MaxVillageLevel, which meant the
            // processor's level up loop could never run on them and the house count sat at the
            // cap of 40. Existing rows still carry the old value; VillageManager.GetVillageInfo
            // and TownService both clamp the level before showing it.
            var minAdminVillageLevel = 30;
            var isAdmin = user.IsAdmin.GetValueOrDefault();
            var villageLevel = isAdmin ? minAdminVillageLevel : 1;
            var village = new Village()
            {
                Id = Guid.NewGuid(),
                ResourcesId = villageResources.Id,
                Level = villageLevel,
                Experience = 0,
                Name = "Village",
                UserId = userId
            };

            Add(village);

            return village;
        }

        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //public IReadOnlyList<VillageHouse> GetVillageHouses(Village village)
        //{
        //    return villageHouses[nameof(Village), village.Id];
        //}

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageHouse> GetOrCreateVillageHouses(Village village)
        {
            var houses = villageHouses[nameof(Village), village.Id];

            var user = GetUser(village.UserId);

            if (user == null || village.Level <= 1)
            {
                return Array.Empty<VillageHouse>();
            }

            var houseCount = RavenNest.BusinessLogic.Game.VillageGrowth.HousesForLevel(village.Level);

            if (user.PatreonTier >= (int)DataModels.Patreon.Rune)
            {
                houseCount = Math.Max(houseCount, 10);
            }

            if (user.PatreonTier >= (int)DataModels.Patreon.Dragon)
            {
                houseCount = Math.Max(houseCount, 20);
            }

            if (user.PatreonTier >= (int)DataModels.Patreon.Abraxas)
            {
                houseCount = Math.Max(houseCount, 30);
            }

            if (houseCount == houses.Count)
            {
                return houses;
            }

            if ((houses == null || houses.Count == 0) && houseCount > 0)
            {
                houses = Enumerable.Range(0, houseCount).Select(x => new VillageHouse
                {
                    Id = Guid.NewGuid(),
                    Created = DateTime.UtcNow,
                    Slot = x,
                    Type = 0,
                    VillageId = village.Id
                }).ToList();

                foreach (var house in houses)
                {
                    Add(house);
                }
            }

            if (houses.Count < houseCount)
            {
                var housesTemp = houses.ToList();

                for (var i = houses.Count; i < houseCount; ++i)
                {
                    var house = new VillageHouse
                    {
                        Id = Guid.NewGuid(),
                        Created = DateTime.UtcNow,
                        Slot = i,
                        Type = 0,
                        VillageId = village.Id
                    };

                    Add(house);

                    housesTemp.Add(house);
                }

                houses = housesTemp;
            }

            if (houses.Count > houseCount)
            {
                var housesTemp = houses.ToList();
                var toRemove = houses.Skip(houseCount).ToArray();
                foreach (var r in toRemove)
                {
                    Remove(r);
                    housesTemp.Remove(r);
                }

                // re-assign slot index
                for (var i = 0; i < housesTemp.Count; ++i)
                {
                    housesTemp[i].Slot = i;
                }

                houses = housesTemp;
            }
            return houses;
        }

        public void ClearAllCharacterSessionStates(Guid userId)
        {
            foreach (var session in this.GetSessionsByUserId(userId))
            {
                ClearCharacterSessionStates(session.Id);
            }
        }

        public void ClearCharacterSessionStates(Guid sessionId)
        {
            this.characterSessionStates.TryRemove(sessionId, out _);
        }

        public void ResetCharacterSessionState(Guid sessionId, Guid characterId)
        {
            ConcurrentDictionary<Guid, CharacterSessionState> states;
            if (!characterSessionStates.TryGetValue(sessionId, out states))
            {
                characterSessionStates[sessionId] = states = new ConcurrentDictionary<Guid, CharacterSessionState>();
            }
            states[characterId] = new CharacterSessionState();
        }

        public CharacterSessionState GetCharacterSessionState(Guid sessionId, Guid characterId)
        {
            // We might need to know which platform the character is being used from so we know where to reply.
            if (!characterSessionStates.TryGetValue(sessionId, out var states))
            {
                states = new ConcurrentDictionary<Guid, CharacterSessionState>();
            }

            if (!states.TryGetValue(characterId, out var state))
            {
                state = new CharacterSessionState();
                state.LastTaskUpdate = DateTime.UtcNow;
                state.LastExpUpdate = DateTime.UtcNow;
                state.LastStateUpdate = DateTime.UtcNow;
                state.SailingRewardAttempted = DateTime.UnixEpoch;
                states[characterId] = state;
                characterSessionStates[sessionId] = states;
            }

            return state;
        }

        public SessionState GetSessionState(Guid sessionId)
        {
            SessionState state;
            if (!sessionStates.TryGetValue(sessionId, out state))
            {
                state = new SessionState();
                sessionStates[sessionId] = state;
            }

            return state;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ServerSettings GetServerSettings(string name)
        {
            return serverSettings.Entities.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ServerSettings GetOrCreateServerSettings(string name)
        {
            var settings = GetServerSettings(name);
            if (settings == null)
            {
                settings = new ServerSettings()
                {
                    Id = Guid.NewGuid(),
                    Name = name
                };
                Add(settings);
            }
            return settings;
        }

        // This is not code, it is a shrimp. Cant you see?
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character FindCharacter(Func<Character, bool> predicate) =>
            characters.Entities.FirstOrDefault(x => x.Deleted == null && predicate(x));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public InventoryItem FindPlayerItem(Guid id, Func<InventoryItem, bool> predicate) =>
            characters.TryGet(id, out var player)
                ? inventoryItems[nameof(Character), player.Id].FirstOrDefault(predicate)
                : null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<InventoryItem> FindPlayerItems(Guid id, Func<InventoryItem, bool> predicate) =>
            characters.TryGet(id, out var player)
                ? inventoryItems[nameof(Character), player.Id].Where(predicate).ToList()
                : null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameSession FindSession(Func<GameSession, bool> predicate) =>
            gameSessions.Entities.FirstOrDefault(predicate);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<DataModels.GameSession> FindSessions(Func<DataModels.GameSession, bool> predicate) =>
            gameSessions.Entities.Where(predicate).ToList();


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameSession GetSessionByCharacterId(Guid characterId, bool allowInactiveSessions = false)
        {
            var character = characters.Entities.FirstOrDefault(x => x.Id == characterId);
            if (character == null || character.UserIdLock == null) return null;
            var sessionOwner = GetUser(character.UserIdLock.Value);
            if (sessionOwner == null) return null;

            if (allowInactiveSessions)
            {
                return gameSessions[nameof(User), sessionOwner.Id].FirstOrDefault();
            }

            return GetActiveSessions().FirstOrDefault(x => x.UserId == sessionOwner.Id);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameSession GetOwnedSessionByUserId(string userId, string platform)
        {
            var access = userAccess.Entities.FirstOrDefault(x =>
                x.PlatformId.Equals(userId, StringComparison.OrdinalIgnoreCase) &&
                x.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));

            if (access == null) return null;

            return GetActiveSessions().FirstOrDefault(x => x.UserId == access.UserId);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameSession GetOwnedSessionByUserId(Guid userId)
        {
            return GetActiveSessions().FirstOrDefault(x => x.UserId == userId);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Obsolete]
        public GameSession GetJoinedSessionByUserId(string userId, string platform)
        {
            var access = userAccess.Entities.FirstOrDefault(x =>
                x.PlatformId.Equals(userId, StringComparison.OrdinalIgnoreCase) &&
                x.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));

            if (access == null) return null;

            var character = characters.Entities.FirstOrDefault(x => x.UserId == access.UserId);
            if (character == null) return null;

            return gameSessions.Entities
                .OrderByDescending(x => x.Started)
                .FirstOrDefault(x =>
                    x.UserId == character.UserIdLock &&
                    (SessionStatus)x.Status == SessionStatus.Active);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User FindUser(Func<User, bool> predicate) =>
            users.Entities.FirstOrDefault(predicate);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User FindUser(string userIdOrUsername)
        {
            if (string.IsNullOrWhiteSpace(userIdOrUsername))
                return null;

            foreach (var user in users.Entities)
            {
                if (user.UserName?.Equals(userIdOrUsername, StringComparison.OrdinalIgnoreCase) ?? false)
                {
                    return user;
                }

                foreach (var access in GetUserAccess(user.Id))
                {
                    if (access.PlatformId.Equals(userIdOrUsername, StringComparison.OrdinalIgnoreCase) ||
                        access.PlatformUsername.Equals(userIdOrUsername, StringComparison.OrdinalIgnoreCase))
                    {
                        return user;
                    }
                }
            }

            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<UserLoyaltyReward> GetLoyaltyRewards()
            => loyaltyRewards.Entities.ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Agreements> GetAllAgreements() => agreements.Entities.ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<InventoryItem> GetAllPlayerItems(Guid characterId) =>
            inventoryItems[nameof(Character), characterId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<UserBankItem> GetUserBankItems(Guid userId)
            => userBankItems[nameof(User), userId].ToList();
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<UserBankItem> GetUserBankItemsByItemId(Guid itemId)
            => userBankItems.Entities.AsList(x => x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserBankItem GetUserBankItem(Guid id) => userBankItems[id];

        #region Streamer shop (tavern shelves)

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerShopListing> GetStreamerShopListings(Guid streamerUserId)
            => streamerShopListings[nameof(User), streamerUserId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public StreamerShopListing GetStreamerShopListing(Guid id) => streamerShopListings[id];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerShopListing> GetAllStreamerShopListings() => streamerShopListings.Entities.ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerShopTransaction> GetStreamerShopTransactions(Guid streamerUserId)
            => streamerShopTransactions[nameof(User), streamerUserId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerShopTransaction> GetStreamerShopTransactionsByListing(Guid listingId)
            => streamerShopTransactions[nameof(StreamerShopListing), listingId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClanImage GetClanImage(Guid id) => clanImages[id];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanImage> GetClanImagesByUser(Guid userId) => clanImages[nameof(User), userId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanImage> GetClanImagesByClan(Guid clanId) => clanImages[nameof(Clan), clanId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanImage> GetAllClanImages() => clanImages.Entities.ToList();

        #endregion

        #region Clan bank

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanBankItem> GetClanBankItems(Guid clanId)
            => clanBankItems[nameof(Clan), clanId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClanBankItem GetClanBankItem(Guid id) => clanBankItems[id];

        /// <summary>
        ///     The clan's stack of one item, matched the way stacking is matched everywhere else.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClanBankItem GetClanBankStack(Guid clanId, StackKey key)
            => clanBankItems[nameof(Clan), clanId].FirstOrDefault(x => x.Key() == key);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanBankLog> GetClanBankLog(Guid clanId)
            => clanBankLog[nameof(Clan), clanId].ToList();

        /// <summary>
        ///     What one character has taken out since a moment, for the daily allowance. Withdrawals
        ///     are the negative rows, and the amount returned is positive.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long GetClanBankWithdrawnSince(Guid characterId, DateTime since)
            => clanBankLog[nameof(Character), characterId]
                .Where(x => x.Time >= since && x.Amount < 0)
                .Sum(x => -x.Amount);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        /// <summary>A clan's join requests, waiting and decided.</summary>
        public IReadOnlyList<ClanJoinRequest> GetClanJoinRequests(Guid clanId)
            => clanJoinRequests[nameof(Clan), clanId].ToList();

        /// <summary>A character's join requests to any clan, waiting and decided.</summary>
        public IReadOnlyList<ClanJoinRequest> GetClanJoinRequestsByCharacter(Guid characterId)
            => clanJoinRequests[nameof(Character), characterId].ToList();

        public ClanJoinRequest GetClanJoinRequest(Guid requestId) => clanJoinRequests[requestId];

        /// <summary>The clan's page settings, or null while the owner has changed nothing.</summary>
        public ClanPageSettings GetClanPageSettings(Guid clanId) => clanPageSettings[nameof(Clan), clanId].FirstOrDefault();
        public CharacterSkillBuild GetCharacterSkillBuild(Guid characterId) => characterSkillBuilds[nameof(Character), characterId].FirstOrDefault();
        public StreamTower GetStreamTower(Guid userId) => streamTowers[nameof(User), userId].FirstOrDefault();
        public IReadOnlyList<StreamTower> GetStreamTowers() => streamTowers.Entities.ToList();
        public IReadOnlyList<TowerClear> GetTowerClears(Guid userId) => towerClears[nameof(User), userId].ToList();
        public IReadOnlyList<TowerClear> GetTowerClears() => towerClears.Entities.ToList();
        /// <summary>The characters that fought in a stream's clears of the tower, each with its count.</summary>
        public IReadOnlyList<TowerClimber> GetTowerClimbers(Guid userId) => towerClimbers[nameof(User), userId].ToList();
        /// <summary>Every fighter's numbers in the won boss fights from v0.9.8.2a on (the tower records).</summary>
        public IReadOnlyList<TowerClearFighter> GetTowerClearFighters() => towerClearFighters.Entities.ToList();
        public IReadOnlyList<TowerClearFighter> GetTowerClearFighters(Guid clearId) => towerClearFighters[nameof(TowerClear), clearId].ToList();
        public IReadOnlyList<TowerClearFighter> GetCharacterTowerFights(Guid characterId) => towerClearFighters[nameof(Character), characterId].ToList();
        public IReadOnlyList<PatreonSupporter> GetPatreonSupporters() => patreonSupporters.Entities.ToList();
        public PatreonSupporter GetPatreonSupporter(Guid id) => patreonSupporters.Entities.FirstOrDefault(x => x.Id == id);
        public CharacterLegendary GetCharacterLegendary(Guid characterId) => characterLegendaries[nameof(Character), characterId].FirstOrDefault();
        public IReadOnlyList<LegendaryFind> GetLegendaryFinds(Guid characterId) => legendaryFinds[nameof(Character), characterId].ToList();
        public IReadOnlyList<LegendaryFind> GetLegendaryFinds() => legendaryFinds.Entities.ToList();
        public IReadOnlyList<ClanPost> GetClanPosts(Guid clanId) => clanPosts[nameof(Clan), clanId].ToList();
        public ClanPost GetClanPost(Guid postId) => clanPosts[postId];
        public IReadOnlyList<ClanPostReport> GetClanPostReports() => clanPostReports.Entities.ToList();
        public ClanPostReport GetClanPostReport(Guid reportId) => clanPostReports[reportId];

        public IReadOnlyList<ClanBankWithdrawalLimit> GetClanBankLimits(Guid clanId)
            => clanBankLimits[nameof(Clan), clanId].ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClanBankWithdrawalLimit GetClanBankLimit(Guid clanId, int roleLevel)
            => clanBankLimits[nameof(Clan), clanId].FirstOrDefault(x => x.RoleLevel == roleLevel);

        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserBankItem GetStashItem(Guid userId, Guid itemId) =>
            userBankItems[nameof(User), userId].FirstOrDefault(x => x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<InventoryItem> GetInventoryItems(Guid characterId) =>
            inventoryItems[nameof(Character), characterId].Where(x => !x.Equipped).ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetCharacter(Guid characterId)
        {
            // a deleted character is gone for everything but its restore (GetCharacterIncludingDeleted)
            var c = characters[characterId];
            return c != null && c.Deleted == null ? c : null;
        }

        /// <summary>The character even while it is held after its player deleted it: for restoring it and removing it for good.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetCharacterIncludingDeleted(Guid characterId) => characters[characterId];

        /// <summary>How long a deleted character is held, restorable from the website, before it is removed for good.</summary>
        public static readonly TimeSpan DeletedCharacterHold = TimeSpan.FromDays(7);

        /// <summary>The account's deleted characters still held (restorable), the newest first.</summary>
        public IReadOnlyList<Character> GetDeletedCharacters(Guid userId)
        {
            var all = characters[nameof(User), userId];
            if (all == null) return Array.Empty<Character>();
            return all.Where(x => x.Deleted != null).OrderByDescending(x => x.Deleted).ToList();
        }

        /// <summary>Every deleted character held longer than <see cref="DeletedCharacterHold"/>.</summary>
        public IReadOnlyList<Character> GetExpiredDeletedCharacters(DateTime now) =>
            characters.Entities.AsList(x => x.Deleted != null && now - x.Deleted.Value >= DeletedCharacterHold);

        // how many characters are held deleted, so the lists only filter while there are any (-1: not counted yet)
        private int heldCharacters = -1;

        private bool AnyHeldCharacters()
        {
            if (heldCharacters < 0)
            {
                var n = 0;
                foreach (var c in characters.Entities) if (c.Deleted != null) n++;
                heldCharacters = n;
            }
            return heldCharacters > 0;
        }

        /// <summary>A character was deleted, restored or removed for good: the lists count the held ones again.</summary>
        public void CharacterHoldChanged() => heldCharacters = -1;

        private static IReadOnlyList<Character> Live(IReadOnlyList<Character> chars)
        {
            if (chars == null) return null;
            for (var i = 0; i < chars.Count; i++)
                if (chars[i].Deleted != null) return chars.Where(x => x.Deleted == null).ToList();
            return chars;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetCharacterByName(string name, string identifier = "0")
        {
            var c = characters.Entities.FirstOrDefault(x => x.Deleted == null && x.Name.ToLower() == name.ToLower());
            if (c == null) return null;
            return GetCharacterByUserId(c.UserId, identifier);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetCharacterByUserId(Guid userId, string identifier = "0")
        {
            var chars = Live(characters[nameof(User), userId]);
            return GetCharacterByIdentifier(chars, identifier);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetCharacterByUserId(string twitchUserId, string identifier)
        {
            var user = GetUserByTwitchId(twitchUserId);
            var chars = user == null ? null : Live(characters[nameof(User), user.Id]);
            return GetCharacterByIdentifier(chars, identifier);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Character> GetCharactersByUserId(Guid userId)
        {
            var user = GetUser(userId);
            return user == null ? null : Live(characters[nameof(User), user.Id]);
        }

        [Obsolete("Use GetCharacterBySession(Guid, Guid, Bool) instead as it uses the Ravenfall UserId instead of a platform id")]
        public Character GetCharacterBySession(Guid sessionId, string userId, string platform, bool updateSession = true)
        {
            var session = GetSession(sessionId, updateSession);
            var characters = GetActiveSessionCharacters(session);

            foreach (var character in characters)
            {
                var uac = GetUserAccess(character.UserId);
                foreach (var a in uac)
                {
                    if (a.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase) &&
                        a.PlatformId.Equals(userId, StringComparison.OrdinalIgnoreCase))
                        return character;
                }
            }

            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetSessionCharacterByUserId(Guid sessionId, Guid userId, bool updateSession = true)
        {
            var session = GetSession(sessionId, updateSession);
            var characters = GetActiveSessionCharacters(session);
            return characters.FirstOrDefault(x => x.UserId == userId);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Character GetSessionCharacter(Guid sessionId, Guid characterId, bool updateSession = true)
        {
            var session = GetSession(sessionId, updateSession);
            var characters = GetActiveSessionCharacters(session);
            return characters.FirstOrDefault(x => x.Id == characterId);
        }


        private Character GetCharacterByIdentifier(IReadOnlyList<Character> chars, string identifier)
        {
            if (identifier != null && identifier.Length > 0)
            {
                var allowedCharacters = "_=qwertyuiopåasdfghjklöäzxcvbnm1234567890".ToArray();
                identifier = string.Join("", identifier.ToArray().Where(x => allowedCharacters.Contains(Char.ToLower(x))));

                if (string.IsNullOrEmpty(identifier))
                {
                    identifier = "0";
                }
            }


            var hasIndex = int.TryParse(identifier, out var index);
            index = index > 0 ? index - 1 : 0;

            if (hasIndex)
            {
                var c1 = chars.FirstOrDefault(x => x.CharacterIndex == index);
                if (c1 != null)
                    return c1;
            }

            foreach (var c in chars.OrderBy(x => x.CharacterIndex))
            {
                if (!string.IsNullOrEmpty(c.Identifier)
                    && !string.IsNullOrEmpty(identifier)
                    && c.Identifier.Equals(identifier, StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }

                if (string.IsNullOrEmpty(identifier) && string.IsNullOrEmpty(c.Identifier))
                {
                    return c;
                }
            }

            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ItemCraftingRequirement> GetCraftingRequirements(Guid itemId) => itemCraftingRequirements[nameof(Item), itemId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Character> GetCharacters(Func<Character, bool> predicate) =>
            characters.Entities.AsList(x => x.Deleted == null && predicate(x));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Character> GetCharacters() =>
            AnyHeldCharacters() ? characters.Entities.AsList(x => x.Deleted == null) : characters.Entities.AsReadOnlyList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<User> GetUsers() => users.Entities.AsReadOnlyList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Clan> GetClans() => clans.Entities.AsReadOnlyList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public InventoryItem GetEquippedItem(Guid characterId, Guid itemId) =>
            inventoryItems[nameof(Character), characterId].FirstOrDefault(x => x.Equipped && x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public InventoryItem GetInventoryItem(Guid inventoryItemId) => inventoryItems[inventoryItemId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public InventoryItem GetInventoryItem(Guid characterId, Guid itemId) =>
            inventoryItems[nameof(Character), characterId].FirstOrDefault(x => !x.Equipped && x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<InventoryItem> GetEquippedItems(Guid characterId) =>
            inventoryItems[nameof(Character), characterId].AsList(x => x.Equipped);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<InventoryItem> GetInventoryItems(Guid characterId, Guid itemId) =>
            inventoryItems[nameof(Character), characterId].AsList(x => !x.Equipped && x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<InventoryItem> GetInventoryItemsByItemId(Guid itemId) =>
            inventoryItems.Entities.AsList(x => x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Item GetItem(Guid id) => items[id];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Item> GetItems() => items.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ItemAttribute> GetItemAttributes() => itemAttributes.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public VendorItem GetVendorItemByItemId(Guid itemId)
            => vendorItems[nameof(Item), itemId].FirstOrDefault();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VendorItem> GetVendorItems() => vendorItems.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VendorTransaction> GetVendorTransactions(DateTime start, DateTime end) => vendorTransaction.Entities.AsList(x => x.Created >= start && x.Created <= end);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItemTransaction> GetMarketItemTransactions() => marketTransactions.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItemTransaction> GetMarketItemTransactions(DateTime start, DateTime end) => marketTransactions.Entities.AsList(x => x.Created >= start && x.Created <= end);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItemTransaction> GetMarketItemTransactions(Guid itemId, DateTime start, DateTime end) => marketTransactions[nameof(Item), itemId].AsList(x => x.Created >= start && x.Created <= end);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItemTransaction> GetMarketItemTransactionsBySeller(Guid seller, DateTime start, DateTime end) => marketTransactions[nameof(Character) + "Seller", seller].AsList(x => x.Created >= start && x.Created <= end);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItemTransaction> GetMarketItemTransactionsByBuyer(Guid buyer, DateTime start, DateTime end) => marketTransactions[nameof(Character) + "Buyer", buyer].AsList(x => x.Created >= start && x.Created <= end);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetMarketItemCount() => marketItems.Entities.Count;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetMarketItemCount(RavenNest.Models.ItemFilter filter) =>
            marketItems.Entities.Where(x => Filter(filter, x)).Count();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItem> GetMarketItems(Guid itemId, string tag = null)
        {
            if (string.IsNullOrEmpty(tag))
                return marketItems[nameof(Item), itemId];

            return marketItems[nameof(Item), itemId].AsList(x => x.Tag == tag);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DataModels.MarketItem GetMarketItem(Guid marketItemId)
        {
            return marketItems[marketItemId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItem> GetMarketItems(int skip, int take)
            => marketItems.Entities.Slice(skip, take);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<DailyAggregatedMarketplaceData> GetMarketplaceReports(DateTime startDateInclusive, DateTime endDateInclusive)
        {
            return dailyAggregatedMarketplaceData.Entities.AsList(x => x.Date >= startDateInclusive && x.Date <= endDateInclusive);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<DailyAggregatedEconomyReport> GetEconomyReports(DateTime startDateInclusive, DateTime endDateInclusive)
        {
            return dailyAggregatedEconomyReport.Entities.AsList(x => x.Date >= startDateInclusive && x.Date <= endDateInclusive);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItem> GetMarketItems() => marketItems.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<MarketItem> GetMarketItems(RavenNest.Models.ItemFilter filter, int skip, int take)
            => marketItems.Entities.Where(x => Filter(filter, x)).Slice(skip, take);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetNextGameEventRevision(Guid sessionId)
        {
            var events = GetSessionEvents(sessionId);
            if (events.Count == 0) return 1;
            return events.Max(x => x.Revision) + 1;
        }

        public int GetNextGameEventRevision(Guid sessionId, int minRevision)
        {
            var events = GetSessionEvents(sessionId);
            if (events.Count == 0) return minRevision + 1;
            var value = events.Max(x => x.Revision) + 1;
            if (value <= minRevision)
                value = minRevision + 1;
            return value;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameSession GetSession(Guid sessionId, bool updateSession = true)
        {
            var session = gameSessions[sessionId];
            if (updateSession && session != null) session.Updated = DateTime.UtcNow;
            return session;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Character> GetSessionCharacters(GameSession currentSession)
        {
            if (currentSession == null) return null;
            return characters[nameof(GameSession), currentSession.UserId].OrderByDescending(x => x.LastUsed).AsList(x => GetUser(x.UserId) != null);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Character> GetActiveSessionCharacters(GameSession currentSession)
        {
            if (currentSession == null) return null;
            return characters[nameof(GameSession), currentSession.UserId]
                .OrderByDescending(x => x.LastUsed)
                .AsList(x => GetUser(x.UserId) != null && x.UserIdLock == currentSession.UserId && x.LastUsed >= currentSession.Started);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Character> GetCharactersByUserLock(System.Guid userIdLock)
        {
            return characters[nameof(GameSession), userIdLock].AsList(x => GetUser(x.UserId) != null);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetUserProperty(Guid userId, string propertyKey, string propertyValue)
        {
            if (userId == Guid.Empty)
            {
                return;
            }

            Update(() =>
            {
                var prop = this.userProperties[nameof(User), userId].FirstOrDefault(x => x.PropertyKey.Equals(propertyKey, StringComparison.InvariantCultureIgnoreCase));
                if (prop == null)
                {
                    prop = new UserProperty();
                    prop.Id = Guid.NewGuid();
                    prop.UserId = userId;
                    prop.PropertyKey = propertyKey;
                    prop.Value = propertyValue;
                    prop.Created = DateTime.UtcNow;
                    prop.Updated = DateTime.UtcNow;
                    userProperties.Add(prop);
                    return;
                }

                prop.Value = propertyValue;
                prop.Updated = DateTime.UtcNow;
            });
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string GetUserProperty(Guid userId, string propertyKey, string defaultPropertyValue = null)
        {
            if (userId == Guid.Empty)
            {
                return defaultPropertyValue;
            }

            var prop = this.userProperties[nameof(User), userId].FirstOrDefault(x => x.PropertyKey.Equals(propertyKey, StringComparison.InvariantCultureIgnoreCase));
            if (prop != null)
            {
                return prop.Value;
            }
            return defaultPropertyValue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClientDevice GetClientDevice(Guid id)
        {
            return clientDevices.TryGet(id, out var device) ? device : null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClientDevice> GetClientDevices(Guid userId)
        {
            return clientDevices[nameof(User), userId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(ClientDevice device) => Update(() => clientDevices.Add(device));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageRoad> GetVillageRoads(Guid villageId) => villageRoads[nameof(Village), villageId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageDecor> GetVillageDecor(Guid villageId) => villageDecor[nameof(Village), villageId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageDecor item) => Update(() => villageDecor.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(VillageDecor item) => Update(() => villageDecor.Remove(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageDecorUnlock> GetVillageDecorUnlocks(Guid villageId) => villageDecorUnlocks[nameof(Village), villageId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageDecorUnlock item) => Update(() => villageDecorUnlocks.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageDecorGift> GetVillageDecorGifts(Guid villageId) => villageDecorGifts[nameof(Village), villageId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageDecorGift item) => Update(() => villageDecorGifts.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageDecorGiftLog item) => Update(() => villageDecorGiftLogs.Add(item));

        // the website's wiki (WikiService)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<WikiPage> GetWikiPages() => wikiPages.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public WikiPage GetWikiPage(Guid id) => wikiPages[id];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<WikiRevision> GetWikiRevisions(Guid pageId) => wikiRevisions[nameof(WikiPage), pageId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public WikiRevision GetWikiRevision(Guid id) => wikiRevisions[id];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(WikiPage item) => Update(() => wikiPages.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(WikiRevision item) => Update(() => wikiRevisions.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterQuest> GetCharacterQuests(Guid characterId) => characterQuests[nameof(Character), characterId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterQuest item) => Update(() => characterQuests.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterQuest item) => characterQuests.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterQuestStats GetCharacterQuestStats(Guid characterId) => characterQuestStats[nameof(Character), characterId].FirstOrDefault();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterQuestStats item) => Update(() => characterQuestStats.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamQuest> GetStreamQuests(Guid streamerUserId) => streamQuests[nameof(User), streamerUserId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamQuest> GetAllStreamQuests() => streamQuests.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamQuest item) => Update(() => streamQuests.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamQuestContribution> GetStreamQuestContributions(Guid streamQuestId) => streamQuestContributions[nameof(StreamQuest), streamQuestId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamQuestContribution item) => Update(() => streamQuestContributions.Add(item));

        /// <summary>What a clan's players did, a row per player and week (ClanQuestManager).</summary>
        public IReadOnlyList<ClanActivity> GetClanActivity(Guid clanId) => clanActivity[nameof(Clan), clanId];
        public IReadOnlyList<ClanActivity> GetClanActivity() => clanActivity.Entities;
        public AddEntityResult Add(ClanActivity item) => Update(() => clanActivity.Add(item));
        public RemoveEntityResult Remove(ClanActivity item) => Update(() => clanActivity.Remove(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterAchievement> GetCharacterAchievements(Guid characterId) => characterAchievements[nameof(Character), characterId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(CharacterAchievement item) => Update(() => characterAchievements.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerQuest> GetStreamerQuests(Guid streamerUserId) => streamerQuests[nameof(User), streamerUserId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerQuest> GetAllStreamerQuests() => streamerQuests.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamerQuest item) => Update(() => streamerQuests.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerQuestEntry> GetStreamerQuestEntries(Guid streamerQuestId) => streamerQuestEntries[nameof(StreamerQuest), streamerQuestId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamerQuestEntry item) => Update(() => streamerQuestEntries.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerQuestBudget> GetStreamerQuestBudgets(Guid streamerUserId) => streamerQuestBudgets[nameof(User), streamerUserId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamerQuestBudget item) => Update(() => streamerQuestBudgets.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageStory> GetVillageStories(Guid streamerUserId) => villageStories[nameof(User), streamerUserId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageStory> GetAllVillageStories() => villageStories.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageStory item) => Update(() => villageStories.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<VillageStoryHelper> GetVillageStoryHelpers(Guid villageStoryId) => villageStoryHelpers[nameof(VillageStory), villageStoryId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageStoryHelper item) => Update(() => villageStoryHelpers.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<StreamerUnlock> GetStreamerUnlocks(Guid streamerUserId) => streamerUnlocks[nameof(User), streamerUserId];

        /// <summary>Every streamer's unlocks (UpdateHonourManager: who was first on a version).</summary>
        public IReadOnlyList<StreamerUnlock> GetAllStreamerUnlocks() => streamerUnlocks.Entities.ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(StreamerUnlock item) => Update(() => streamerUnlocks.Add(item));

        public RemoveEntityResult Remove(StreamerUnlock item) => Update(() => streamerUnlocks.Remove(item));

        public IReadOnlyList<BoatLookUnlock> GetBoatLookUnlocks(Guid userId) => boatLookUnlocks[nameof(User), userId];
        public AddEntityResult Add(BoatLookUnlock item) => Update(() => boatLookUnlocks.Add(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public VillageRoad GetVillageRoad(Guid id) => villageRoads.TryGet(id, out var road) ? road : null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AddEntityResult Add(VillageRoad road) => Update(() => villageRoads.Add(road));

        /// <summary>Saves a change to an entity soon, as Add and Remove do.</summary>
        public void Touch() => ScheduleNextSave();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        /// <summary>Every user's property of a key (hero mode's leaderboard reads the streamers' best runs).</summary>
        public IEnumerable<UserProperty> GetUserPropertiesWithKey(string propertyKey)
            => userProperties.Entities.Where(x => x.PropertyKey != null && x.PropertyKey.Equals(propertyKey, StringComparison.InvariantCultureIgnoreCase));

        public IReadOnlyList<UserProperty> GetUserProperties(Guid userId)
        {
            return this.userProperties[nameof(User), userId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ExpMultiplierEvent GetActiveExpMultiplierEvent() =>
            this.expMultiplierEvents?.Entities?
            .Where(x => x.StartTime <= DateTime.UtcNow && x.EndTime >= DateTime.UtcNow)
            .OrderByDescending(x => x.Multiplier)
            .FirstOrDefault();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameEvent> GetSessionEvents(GameSession gameSession) => GetUserEvents(gameSession.UserId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameEvent> GetSessionEvents(Guid sessionId) => GetUserEvents(GetSession(sessionId).UserId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<DataModels.UserNotification> GetNotifications(Guid userId)
            => notifications[nameof(User), userId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameEvent> GetUserEvents(Guid userId) => gameEvents[nameof(User), userId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserAccess GetUserAccess(Guid userId, string platform) =>
            userAccess[nameof(User), userId].FirstOrDefault(x => x.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<UserAccess> GetUserAccess(Guid userId) => userAccess[nameof(User), userId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User GetUser(Guid userId) => users[userId];
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Pet GetActivePet(Guid characterId) => pets[nameof(Character), characterId].FirstOrDefault(x => x.Active && !string.IsNullOrEmpty(x.Species)); // a battle pet (old rows have no species)

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Pet> GetPets(Guid characterId) => pets[nameof(Character), characterId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Pet GetPet(Guid id) => pets[id];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User GetUserByTwitchId(string userId)
        {
            return GetUser(userId, "twitch");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User GetUserByKickId(string userId)
        {
            return GetUser(userId, "kick");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User GetUserByDiscordId(long discordUserId)
        {
            return GetUser(discordUserId.ToString(), "discord");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User GetUser(string platformId, string platform)
        {
            platformId = platformId?.ToLower()?.Trim();
            if (string.IsNullOrEmpty(platformId) || platformId == "0") return null;

            var access = userAccess.Entities.FirstOrDefault(x =>
                x.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase) &&
                x.PlatformId.Equals(platformId, StringComparison.OrdinalIgnoreCase));


            if (access != null)
            {
                return GetUser(access.UserId);
            }

            return null;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public User GetUserByUsername(string username)
        {
            username = username?.ToLower()?.Trim();
            if (string.IsNullOrEmpty(username)) return null;

            var user = users.Entities.FirstOrDefault(x =>
                x != null && x.UserName != null && x.UserName.Equals(username, StringComparison.OrdinalIgnoreCase));

            // Falls back to the platform name so someone who renamed themselves is still found while
            // only one of the two copies has caught up. Matching UserName alone meant the Discord
            // endpoints reported "no such user" for accounts that plainly exist.
            return user ?? FindUser(username);
        }

        //.OrderBy(x => x.Created)
        //.FirstOrDefault();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserLoyalty GetUserLoyalty(Guid userId, Guid streamerUserId)
            => loyalty[nameof(User), userId].FirstOrDefault(x => x.StreamerUserId == streamerUserId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<UserLoyalty> GetUserLoyalties(Guid userId) => loyalty[nameof(User), userId];
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<UserLoyalty> GetStreamerLoyalties(Guid userId) => loyalty["Streamer", userId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserPatreon GetPatreonUser(Guid userId) =>
            patreons[nameof(User), userId].FirstOrDefault(x => x != null);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserPatreon GetPatreonUser(long patreonId) =>
            patreons.Entities.FirstOrDefault(x => x.PatreonId == patreonId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UserNotification GetNotification(Guid id) => notifications[id];


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameSession> GetSessionsByUserId(Guid userId)
        {
            return gameSessions[nameof(User), userId]
                    .OrderByDescending(x => x.Started).ToList();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GameSession GetSessionByUserId(Guid userId, bool updateSession = true, bool mustBeActive = true)
        {
            var session = gameSessions[nameof(User), userId]
                    .OrderByDescending(x => x.Started)
                    .FirstOrDefault(x => !mustBeActive || (mustBeActive && x.Stopped == null));
            if (updateSession && session != null) session.Updated = DateTime.UtcNow;
            return session;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<RedeemableItem> GetRedeemableItems() => redeemableItems.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<ItemRecipe> GetItemRecipes()
        {
            return itemRecipes.Entities;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ItemRecipe GetItemRecipe(Guid recipeId)
        {
            return itemRecipes[recipeId];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ItemRecipeIngredient> GetItemRecipeIngredientsByItem(Guid itemId)
        {
            return itemRecipeIngredients[nameof(Item), itemId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ItemRecipe GetItemRecipeByItem(Guid itemId)
        {
            return itemRecipes[nameof(Item), itemId].FirstOrDefault();
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ResourceItemDrop GetResourceItemDrop(Guid itemId)
        {
            return resourceItemDrops[nameof(Item), itemId].FirstOrDefault();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ItemRecipeIngredient> GetRecipeIngredients(Guid recipeId)
        {
            return itemRecipeIngredients[nameof(ItemRecipe), recipeId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RedeemableItem GetRedeemableItemByItemId(Guid itemId) => redeemableItems[nameof(Item), itemId].FirstOrDefault(x => x.ItemId == itemId);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterSessionActivity GetSessionActivity(Guid sessionId, Guid characterId)
        {
            return characterSessionActivities[nameof(Character), characterId].FirstOrDefault(x => x.SessionId == sessionId);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Resources GetResources(Guid resourcesId) => resources[resourcesId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Resources GetResources(Character character)
        {
            if (character == null) return null;
            return GetResources(GetUser(character.UserId));
        }

        /// <summary>
        ///     Null when there is nothing to return, which includes the user being null. A character
        ///     can outlive the user row it points at, and <see cref="GetUser"/> returns null rather
        ///     than throwing for one that has gone, so this was the throw at the end of that chain.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Resources GetResources(User user)
        {
            if (user?.Resources == null) return null;
            if (resources.TryGet(user.Resources.Value, out var rsx))
                return rsx;
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Statistics GetStatistics(Guid statisticsId) => statistics[statisticsId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public SyntyAppearance GetAppearance(Guid? syntyAppearanceId) =>
            syntyAppearanceId == null ? null : syntyAppearances[syntyAppearanceId.Value];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterSkillRecord GetCharacterSkillRecord(Guid id, int skillIndex)
        {
            return characterSkillRecords[nameof(Character), id].FirstOrDefault(x => x.SkillIndex == skillIndex);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterSkillRecord> GetCharacterSkillRecords(Guid characterId)
        {
            return characterSkillRecords[nameof(Character), characterId];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterSkillRecord> GetSkillRecords(int skillIndex)
        {
            return characterSkillRecords.Entities.AsList(x => x.SkillIndex == skillIndex);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterSkillRecord> GetSkillRecords(int skillIndex, ICollection<Guid> characterIds)
        {
            var records = new List<CharacterSkillRecord>();
            foreach (var characterId in characterIds)
            {
                var sr = GetCharacterSkillRecord(characterId, skillIndex);
                if (sr == null)
                {
                    var character = GetCharacter(characterId);
                    var skills = GetCharacterSkills(character.SkillsId);
                    var skill = skills.GetSkill(skillIndex);
                    // slow. But add it.
                    var lv = skill.Level;
                    if (lv < 1 || lv > GameMath.MaxLevel + 10 || double.IsNaN(lv))
                        lv = 1;

                    sr = new CharacterSkillRecord
                    {
                        CharacterId = characterId,
                        DateReached = DateTime.UtcNow,
                        Id = Guid.NewGuid(),
                        SkillExperience = skill.Experience,
                        SkillLevel = lv,
                        SkillIndex = skillIndex,
                        SkillName = skill.Name
                    };

                    Add(sr);
                }

                records.Add(sr);
            }
            return records;
            //return characterSkillRecords.Entities.AsList(x => characterIds.Contains(x.CharacterId) && x.SkillIndex == skillIndex);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterSkillRecord> GetSkillRecords(int skillIndex, int level)
        {
            return characterSkillRecords.Entities.AsList(x => x.SkillIndex == skillIndex && x.SkillLevel == level);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Skills GetCharacterSkills(Guid skillsId) => characterSkills[skillsId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Skill> GetSkills() => skills.Entities.ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Skill GetSkill(Guid skillId) => skills[skillId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterClanSkillCooldown> GetClanSkillCooldowns(Guid characterId)
            => characterClanSkillCooldown[nameof(Character), characterId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterClanSkillCooldown GetClanSkillCooldown(Guid characterId, Guid skillId)
        {
            var cd = characterClanSkillCooldown[nameof(Character), characterId].FirstOrDefault(x => x.SkillId == skillId);
            if (cd == null)
            {
                var now = DateTime.UtcNow;
                cd = new CharacterClanSkillCooldown
                {
                    Id = Guid.NewGuid(),
                    SkillId = skillId,
                    CharacterId = characterId,
                    CooldownStart = now,
                    CooldownEnd = now,
                };

                Add(cd);
            }
            return cd;
        }

        /// <summary>
        ///     The character's enchanting cooldown, or null when there is nothing to be on cooldown
        ///     for: no clan, no clan skills, or a clan that has never levelled Enchanting.
        ///
        ///     Every step here can legitimately come back empty, and the last two used to be
        ///     dereferenced without checking, so a clan that had not touched enchanting threw a
        ///     NullReferenceException instead of returning null. Callers have to handle null anyway
        ///     because the no clan case has always returned it.
        /// </summary>
        public CharacterClanSkillCooldown GetEnchantmentCooldown(Guid characterId)
        {
            var clanMembership = GetClanMembership(characterId);
            if (clanMembership == null)
                return null;

            var skills = GetClanSkills(clanMembership.ClanId);
            if (skills == null || skills.Count == 0)
                return null;

            var enchantingSkill = GetSkills().FirstOrDefault(x => x.Name == "Enchanting");
            if (enchantingSkill == null)
                return null;

            var clanSkill = skills.FirstOrDefault(x => x.SkillId == enchantingSkill.Id);
            if (clanSkill == null)
                return null;

            return GetClanSkillCooldown(characterId, clanSkill.Id);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanSkill> GetClanSkills(Guid clanId) => clanSkills[nameof(Clan), clanId];
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanSkill> GetClanSkills() => clanSkills.Entities.ToList();
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Clan GetClan(Guid clanId) => clans[clanId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterClanInvite GetClanInvite(Guid inviteId) => clanInvites[inviteId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterClanInvite> GetClanInvitesByCharacter(Guid characterId) => clanInvites[nameof(Character), characterId];
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterClanInvite> GetClanInvitesSent(Guid userId) => clanInvites[nameof(User), userId];
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterClanInvite> GetClanInvites(Guid clanId) => clanInvites[nameof(Clan), clanId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterClanMembership> GetClanMemberships(Guid clanId)
        {
            return clanMemberships[nameof(Clan), clanId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Clan GetClanByOwner(Guid userId)
        {
            return clans[nameof(User), userId].FirstOrDefault(x => x != null);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClanRolePermissions GetClanRolePermissions(Guid roleId)
        {
            return clanRolePermissions[nameof(ClanRole), roleId].FirstOrDefault(x => x != null);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterClanMembership GetClanMembership(Guid characterId) =>
            clanMemberships[nameof(Character), characterId].FirstOrDefault(x => x != null);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ClanRole GetClanRole(Guid roleId) =>
            clanRoles[roleId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ClanRole> GetClanRoles(Guid clanId) =>
            clanRoles[nameof(Clan), clanId];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ItemDrop> GetItemDrops()
            => itemDrops.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<ResourceItemDrop> GetResourceItemDrops()
            => resourceItemDrops.Entities;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CharacterState GetCharacterState(Guid? stateId) => stateId == null ? null : characterStates[stateId.Value];


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<CharacterStatusEffect> GetCharacterStatusEffects(Guid characterId)
        {
            return characterStatusEffects[nameof(Character), characterId];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameSession> GetActiveSessions() => gameSessions.Entities
                    .OrderByDescending(x => x.Started)
                    .AsList(x => x.Stopped == null && DateTime.UtcNow - x.Updated <= TimeSpan.FromSeconds(SessionTimeoutSeconds));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameSession> GetLatestSessions() => gameSessions.Entities
                .OrderByDescending(x => x.Started)
                .GroupBy(x => x.UserId)
                .Select(x => x.FirstOrDefault()).ToList();


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<GameSession> GetSessions() => gameSessions.Entities.OrderByDescending(x => x.Started).ToList();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public InventoryItem GetEquippedItem(Guid characterId, ItemCategory category)
        {
            foreach (var invItem in inventoryItems[nameof(Character), characterId].Where(x => x.Equipped))
            {
                var item = GetItem(invItem.ItemId);
                if (item.Category == (int)category) return invItem;
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Village GetVillageBySession(GameSession session) => villages[nameof(User), session.UserId].FirstOrDefault(x => x != null);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Village GetVillageByUserId(Guid userId) => villages[nameof(User), userId].FirstOrDefault(x => x != null);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Village GetVillage(Guid villageId) => villages[villageId];
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<Village> GetVillages() => villages.Entities.ToList();
        #endregion

        #region Remove Entities

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Item item) => items.Remove(item);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(VendorTransaction item) => vendorTransaction.Remove(item);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ItemStatusEffect statusEffect) => itemStatusEffects.Remove(statusEffect);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterStatusEffect statusEffect) => characterStatusEffects.Remove(statusEffect);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ItemRecipe item) => itemRecipes.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ItemRecipeIngredient item) => itemRecipeIngredients.Remove(item);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(VendorItem item) => vendorItems.Remove(item);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ItemDrop entity) => itemDrops.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(DailyAggregatedMarketplaceData item) => dailyAggregatedMarketplaceData.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(DailyAggregatedEconomyReport item) => dailyAggregatedEconomyReport.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(MarketItemTransaction item) => marketTransactions.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(UserPatreon item) => patreons.Remove(item);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterClanSkillCooldown item) => characterClanSkillCooldown.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(UserProperty item) => userProperties.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ClientDevice item) => Update(() => clientDevices.Remove(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(VillageRoad item) => Update(() => villageRoads.Remove(item));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ClanRolePermissions item) => clanRolePermissions.Remove(item);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(VillageHouse item) => villageHouses.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterSkillRecord item) => characterSkillRecords.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ResourceItemDrop item) => resourceItemDrops.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Pet item) => pets.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(UserBankItem item) => userBankItems.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ClanBankItem item) => clanBankItems.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ClanBankLog item) => clanBankLog.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(StreamerShopListing item) => streamerShopListings.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ClanBankWithdrawalLimit item) => clanBankLimits.Remove(item);
        public RemoveEntityResult Remove(ClanJoinRequest item) => clanJoinRequests.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Agreements item) => agreements.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(RedeemableItem entity) => redeemableItems.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(UserNotification entity) => notifications.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(UserLoyalty entity) => loyalty.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Clan entity) => this.clans.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterClanInvite entity) => this.clanInvites.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ClanRole entity) => this.clanRoles.Remove(entity);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterClanMembership entity) => this.clanMemberships.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterSessionActivity ev) => characterSessionActivities.Remove(ev);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(GameEvent ev) => gameEvents.Remove(ev);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(ItemCraftingRequirement entity) => itemCraftingRequirements.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(UserAccess item) => userAccess.Remove(item);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(User user) => users.Remove(user);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(SyntyAppearance entity) => syntyAppearances.Remove(entity);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Skills skill) => characterSkills.Remove(skill);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(CharacterState state) => characterStates.Remove(state);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Statistics stat) => statistics.Remove(stat);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Character character) => characters.Remove(character);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Resources res) => resources.Remove(res);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(Village res) => villages.Remove(res);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(MarketItem marketItem) => marketItems.Remove(marketItem);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RemoveEntityResult Remove(InventoryItem invItem) => inventoryItems.Remove(invItem);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RemoveRange(IReadOnlyList<InventoryItem> items) => items.ForEach(x => Remove(x));

        #endregion

        #region Persistence

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ScheduleNextSave()
        {
            if (scheduleHandler != null) return;
            scheduleHandler = kernel.SetTimeout(SaveChanges, SaveInterval);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ScheduleNextBackup()
        {
            if (backupHandler != null) return;
            backupHandler = kernel.SetTimeout(CreateBackup, BackupInterval);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private T Update<T>(Func<T> update)
        {
            if (update == null) return default;
            var result = update.Invoke();
            ScheduleNextSave();
            return result;
        }
        private void Update(Action update)
        {
            if (update == null) return;
            update.Invoke();
            ScheduleNextSave();
        }

        public void Flush()
        {
            SaveChanges();
        }

        private void CreateBackup()
        {
            try
            {
                backupProvider.CreateBackup(entitySets);
            }
            catch (Exception exc)
            {
                logger.LogError("Failed to create data backup: " + exc);
            }
            finally
            {
                ScheduleNextBackup();
            }
        }

        public byte[] GetCompressedEntities()
        {
            try
            {
                using (var memoryStream = new MemoryStream())
                {
                    backupProvider.WriteCompressedEntitiesToStream(memoryStream, entitySets);
                    return memoryStream.ToArray();
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Failed to get entity data stream: " + exc);
                return null;
            }
        }

        public DateTime LastDbWriteCompleted { get; private set; }
        public DateTime LastDbWriteStarted { get; private set; }
        public int LastDbWriteCount { get; private set; }
        public IReadOnlyDictionary<string, int> LastDbWriteEntities { get; private set; } = new Dictionary<string, int>();
        public TimeSpan LastDbWriteDuration { get; private set; }

        private void SaveChanges()
        {
            kernel.ClearTimeout(scheduleHandler);
            scheduleHandler = null;
            var lastQuery = "";
            var entityType = "";
            var errorSaving = false;
            var genericException = false;
            int savedEntitiesCount = 0;
            var lastSavedEntities = new Dictionary<string, int>();
            var ts = Stopwatch.GetTimestamp();
            var start = DateTime.UtcNow;
            try
            {
                lock (SyncLock)
                {
                    logger.LogDebug("Saving all pending changes to the database.");

                    foreach (var entitySet in entitySets)
                    {
                        var name = entitySet.GetName();
                        var fullName = entitySet.GetFullName();
                        try
                        {
                            // A batch that fails is written again one entity at a time, so one bad row no longer holds
                            // back every other change of its type (it used to fail the whole set, retried every two
                            // seconds for ever); a row that keeps failing waits longer each time (see FailedSave).
                            var setFailed = false;
                            var queue = BuildSaveQueue(entitySet);
                            while (queue.TryDequeue(out var saveData))
                            {
                                if (saveData.Entities.Count == 0)
                                {
                                    continue;
                                }

                                entityType = fullName;
                                if (TryWriteBatch(saveData, out var written, out var failedQuery, out var batchError))
                                {
                                    lastSavedEntities.TryGetValue(name, out var c);
                                    lastSavedEntities[name] = c + written;
                                    savedEntitiesCount += written;
                                    entitySet.ClearSaved(saveData.Changes);
                                    continue;
                                }

                                lastQuery = failedQuery;
                                if (saveData.Entities.Count == 1)
                                {
                                    setFailed = true;
                                    NoteFailedSave(fullName, saveData, failedQuery, batchError);
                                    continue;
                                }

                                var failedInARow = 0;
                                for (var i = 0; i < saveData.Entities.Count; ++i)
                                {
                                    var change = saveData.Changes[i];
                                    var single = new EntityStoreItems(saveData.State, new[] { saveData.Entities[i] }, new[] { change });
                                    if (TryWriteBatch(single, out written, out failedQuery, out var singleError))
                                    {
                                        failedInARow = 0;
                                        lastSavedEntities.TryGetValue(name, out var c);
                                        lastSavedEntities[name] = c + written;
                                        savedEntitiesCount += written;
                                        entitySet.ClearSaved(single.Changes);
                                    }
                                    else
                                    {
                                        setFailed = true;
                                        NoteFailedSave(fullName, single, failedQuery, singleError);
                                        if (++failedInARow >= 3)
                                        {
                                            // more likely the database than these rows: the rest waits for the next save
                                            break;
                                        }
                                    }
                                }

                                if (failedInARow >= 3)
                                {
                                    logger.LogError("Saving " + fullName + " failed for several rows in a row; the rest of its changes wait for the next save.");
                                    break;
                                }
                            }

                            if (setFailed)
                            {
                                errorSaving = true;
                            }

                            // what keeps failing (now or waiting for its retry) stays on disk with the set's other
                            // unsaved changes until it is written; a row waiting for its retry is not tried, so
                            // setFailed alone would forget it
                            if (setFailed || HasFailingChanges(entitySet))
                            {
                                backupProvider.WritePendingChanges(entitySet);
                            }
                            else
                            {
                                backupProvider.ClearPendingChanges(entitySet);
                            }
                        }
                        catch (SqlException exc)
                        {
                            errorSaving = true;
                            backupProvider.WritePendingChanges(entitySet);
                            logger.LogError("Failed to save " + entityType + " to DB! Pending changes kept and query saved. Exception: " + exc);
                            File.WriteAllText(Path.Combine(FolderPaths.GeneratedDataPath, entityType + "_error_query.sql"), lastQuery);
                        }
                    }

                    //var queue = BuildSaveQueue();
                    //while (queue.TryPeek(out var saveData))
                    //{
                    //    if (saveData.Entities.Count == 0)
                    //    {
                    //        queue.Dequeue();
                    //        continue;
                    //    }
                    //    using (var con = db.GetConnection())
                    //    {
                    //        con.Open();
                    //        var query = queryBuilder.Build(saveData);
                    //        if (query == null || string.IsNullOrEmpty(query.Command))
                    //        {
                    //            queue.Dequeue();
                    //            continue;
                    //        }
                    //        entityType = saveData.Entities[0]?.GetType().FullName;
                    //        var command = con.CreateCommand();
                    //        lastQuery = command.CommandText = query.Command;
                    //        var result = command.ExecuteNonQuery();
                    //        ClearChangeSetState(saveData);
                    //        queue.Dequeue();
                    //        con.Close();
                    //    }
                    //}
                    //backupProvider.ClearRestorePoint();
                }
            }
            //catch (SqlException exc)
            //{
            //    CreateBackup();
            //    backupProvider.CreateRestorePoint(entitySets);
            //    logger.LogError("ERROR SAVING DATA [Type: " + entityType + "](CREATING RESTORE POINT!!) " + exc);
            //    File.WriteAllText(Path.Combine(FolderPaths.GeneratedData, entityType + "_error_query.sql"), lastQuery);
            //}
            catch (Exception exc)
            {
                logger.LogError("ERROR SAVING DATA!! " + exc);
                genericException = true;
                // log this
            }
            finally
            {
                LastDbWriteCount = savedEntitiesCount;
                LastDbWriteStarted = start;
                LastDbWriteCompleted = DateTime.UtcNow;
                LastDbWriteEntities = new Dictionary<string, int>(lastSavedEntities);
                LastDbWriteDuration = Stopwatch.GetElapsedTime(ts);
                if (LastDbWriteCount > 0)
                {
                    MessageBus.Shared.Send("OnDataSaved");
                }
                ScheduleNextSave();
            }

            if (!genericException)
            {
                RaiseSaveCompleted(start, clean: !errorSaving);
            }

            if (errorSaving)
            {
                CreateBackup();
            }
        }

        /// <summary>
        /// After each save to the database, with the time it started and whether every write succeeded. Anything
        /// changed before it started was written, unless the save was not clean or the row waits for a retry
        /// (<see cref="IsSaved(Character, bool)"/>). The v2 game connection uses it to tell the game which saves are
        /// stored, so the game can forget them.
        /// </summary>
        public event Action<DateTime, bool> SaveCompleted;

        /// <summary>
        /// A stack was added, removed or changed, by any code: what the v2 connection's inventory feed follows, so
        /// the games hear of every inventory change and not only those of some commands. On the changing thread.
        /// </summary>
        public event Action<InventoryItem> InventoryItemChanged;

        private void RaiseSaveCompleted(DateTime started, bool clean)
        {
            var handlers = SaveCompleted;
            if (handlers == null)
            {
                return;
            }

            foreach (Action<DateTime, bool> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(started, clean);
                }
                catch (Exception exc)
                {
                    logger.LogError("A SaveCompleted handler failed: " + exc);
                }
            }
        }

        /// <summary>
        /// Whether a change made to the character's saved rows (character, skills, state) before a save that just
        /// completed was written by it. After a clean save, only a row waiting out a retry back-off is missing; after
        /// one with failures, a row still holding an unsaved change may be one that failed, so it counts as not saved
        /// (even if the change is newer: the next save settles it).
        /// </summary>
        public bool IsSaved(Character character, bool cleanSave)
        {
            if (cleanSave)
            {
                return !failedSaves.ContainsKey(character.Id)
                    && (character.SkillsId == Guid.Empty || !failedSaves.ContainsKey(character.SkillsId))
                    && (character.StateId == Guid.Empty || !failedSaves.ContainsKey(character.StateId));
            }

            return !characters.HasUnsavedChange(character.Id)
                && (character.SkillsId == Guid.Empty || !characterSkills.HasUnsavedChange(character.SkillsId))
                && (character.StateId == Guid.Empty || !characterStates.HasUnsavedChange(character.StateId));
        }

        private void HandleSqlError(DataSaveError saveError)
        {
        }

        private DataSaveError ParseSqlError(string error)
        {
            if (error.Contains("duplicate key"))
            {
                return ParseDuplicateKeyError(error);
            }

            if (error.Contains("insert the value NULL into"))
            {
                return ParseNullInsertError(error);
            }

            return null;
        }

        private DataSaveError ParseNullInsertError(string error)
        {
            return null;
            // TODO
        }

        private DataSaveError ParseDuplicateKeyError(string error)
        {
            var id = error.Split('(').Last().Split(')').First();
            var type = error.Split(new string[] { "'dbo." }, StringSplitOptions.None).Last().Split("'").First();
            return null;
            // TODO
        }

        private void ClearChangeSetState(EntityStoreItems items = null)
        {
            foreach (var set in entitySets)
            {
                if (items == null)
                    set.ClearChanges();
                else
                    set.Clear(items.Entities);
            }
        }

        private Queue<EntityStoreItems> BuildSaveQueue(IEntitySet set)
        {
            var queue = new Queue<EntityStoreItems>();
            var addedItems = JoinChangeSets(set.Added);
            foreach (var batch in CreateBatches(EntityState.Added, addedItems, SaveMaxBatchSize))
            {
                queue.Enqueue(batch);
            }

            var updateItems = JoinChangeSets(set.Updated);
            foreach (var batch in CreateBatches(EntityState.Modified, updateItems, SaveMaxBatchSize))
            {
                queue.Enqueue(batch);
            }

            var deletedItems = JoinChangeSets(set.Removed);
            foreach (var batch in CreateBatches(EntityState.Deleted, deletedItems, SaveMaxBatchSize))
            {
                queue.Enqueue(batch);
            }

            return queue;
        }


        private Queue<EntityStoreItems> BuildSaveQueue()
        {
            var queue = new Queue<EntityStoreItems>();
            var addedItems = JoinChangeSets(entitySets.SelectAsArray(x => x.Added));
            foreach (var batch in CreateBatches(EntityState.Added, addedItems, SaveMaxBatchSize))
            {
                queue.Enqueue(batch);
            }

            var updateItems = JoinChangeSets(entitySets.SelectAsArray(x => x.Updated));
            foreach (var batch in CreateBatches(EntityState.Modified, updateItems, SaveMaxBatchSize))
            {
                queue.Enqueue(batch);
            }

            var deletedItems = JoinChangeSets(entitySets.SelectAsArray(x => x.Removed));
            foreach (var batch in CreateBatches(EntityState.Deleted, deletedItems, SaveMaxBatchSize))
            {
                queue.Enqueue(batch);
            }

            return queue;
        }

        private ICollection<EntityStoreItems> CreateBatches(EntityState state, IReadOnlyList<EntityChangeSet> items, int batchSize)
        {
            if (items == null || items.Count == 0) return new List<EntityStoreItems>();

            // each change with its version now, so the save clears only what did not change again while it was written;
            // rows that failed lately wait out their back-off
            var now = DateTime.UtcNow;
            var ready = new List<EntityChangeSet>(items.Count);
            foreach (var item in items)
            {
                if (item?.Entity == null) continue;
                if (failedSaves.TryGetValue(item.Entity.Id, out var failed) && failed.RetryAfter > now) continue;
                ready.Add(item);
            }

            var batchList = new List<EntityStoreItems>(ready.Count / batchSize + 1);
            for (var start = 0; start < ready.Count; start += batchSize)
            {
                var count = Math.Min(batchSize, ready.Count - start);
                var entities = new IEntity[count];
                var changes = new SavedChange[count];
                for (var i = 0; i < count; ++i)
                {
                    var change = ready[start + i];
                    entities[i] = change.Entity;
                    changes[i] = new SavedChange(change, change.Version);
                }
                batchList.Add(new EntityStoreItems(state, entities, changes));
            }
            return batchList;
        }

        /// <summary>A row whose save failed: how often, and when to try it again.</summary>
        private readonly struct FailedSave
        {
            public FailedSave(int failures, DateTime retryAfter)
            {
                Failures = failures;
                RetryAfter = retryAfter;
            }

            public int Failures { get; }
            public DateTime RetryAfter { get; }
        }

        private readonly ConcurrentDictionary<Guid, FailedSave> failedSaves = new ConcurrentDictionary<Guid, FailedSave>();

        /// <summary>Whether an unsaved change of the set belongs to a row that failed to save and has not been written since.</summary>
        private bool HasFailingChanges(IEntitySet set)
        {
            if (failedSaves.IsEmpty) return false;
            foreach (var change in set.Added.Concat(set.Updated).Concat(set.Removed))
            {
                if (change.Entity != null && failedSaves.ContainsKey(change.Entity.Id)) return true;
            }

            return false;
        }

        /// <summary>Writes one batch in its own connection; false (and the query and error) if the database refused it.</summary>
        private bool TryWriteBatch(EntityStoreItems saveData, out int written, out string failedQuery, out Exception error)
        {
            written = 0;
            failedQuery = null;
            error = null;
            var query = queryBuilder.Build(saveData);
            if (query == null || query.Commands.Count == 0)
            {
                return true;
            }

            try
            {
                using (var con = db.GetConnection())
                {
                    con.Open();
                    // An insert split into several commands runs in one transaction: if a later part failed, the rows
                    // of the earlier parts would already be in the database and the row by row retry below would
                    // fail them on their keys for ever. Updates and deletes can simply be written again, so they run
                    // without one and hold no row locks across the batch (a long transaction here can deadlock with
                    // anything else that touches these tables while the server saves).
                    using var transaction = saveData.State == EntityState.Added && query.Commands.Count > 1
                        ? con.BeginTransaction()
                        : null;
                    foreach (var part in query.Commands)
                    {
                        using var command = con.CreateCommand();
                        command.Transaction = transaction;
                        command.CommandText = part.Text;
                        command.Parameters.AddRange(part.Parameters.ToArray());
                        written += command.ExecuteNonQuery();
                    }
                    transaction?.Commit();
                    con.Close();
                }

                foreach (var entity in saveData.Entities)
                {
                    if (entity != null) failedSaves.TryRemove(entity.Id, out _);
                }
                return true;
            }
            catch (SqlException exc)
            {
                failedQuery = query.Command;
                error = exc;
                return false;
            }
        }

        /// <summary>
        /// A row the database refused: logged with its type and id, its query kept as before, and tried again after a
        /// wait that doubles each time (up to five minutes), so it neither blocks others nor floods the log.
        /// </summary>
        private void NoteFailedSave(string entityType, EntityStoreItems single, string query, Exception error)
        {
            var entity = single.Entities.Count > 0 ? single.Entities[0] : null;
            if (entity == null) return;

            failedSaves.TryGetValue(entity.Id, out var previous);
            var failures = previous.Failures + 1;
            var wait = TimeSpan.FromSeconds(Math.Min(300, Math.Pow(2, Math.Min(failures, 9))));
            failedSaves[entity.Id] = new FailedSave(failures, DateTime.UtcNow + wait);

            if (failures == 1 || failures % 10 == 0)
            {
                logger.LogError("Failed to save " + entityType + " " + entity.Id + " (" + single.State + ", failure " + failures + ", next try in " + wait.TotalSeconds + " s): " + error?.Message);
                try
                {
                    File.WriteAllText(Path.Combine(FolderPaths.GeneratedDataPath, entityType + "_error_query.sql"), query ?? "");
                }
                catch { }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IReadOnlyList<EntityChangeSet> JoinChangeSets(params IEnumerable<EntityChangeSet>[] changesets) =>
            changesets.SelectMany(x => x).OrderBy(x => x.LastModified).AsReadOnlyList();

        public bool RemoveFromStash(UserBankItem bankItemScroll, int amount)
        {
            if (bankItemScroll == null || bankItemScroll.Amount < amount)
                return false;

            var left = bankItemScroll.Amount - amount;
            if (left == 0)
            {
                Remove(bankItemScroll);
            }
            else
            {
                bankItemScroll.Amount -= amount;
            }

            return true;
        }

        public Skills GenerateSkills()
        {
            return new Skills
            {
                Id = Guid.NewGuid(),
                HealthLevel = 10,
                AttackLevel = 1,
                CraftingLevel = 1,
                CookingLevel = 1,
                DefenseLevel = 1,
                FarmingLevel = 1,
                FishingLevel = 1,
                MagicLevel = 1,
                MiningLevel = 1,
                RangedLevel = 1,
                SailingLevel = 1,
                SlayerLevel = 1,
                StrengthLevel = 1,
                WoodcuttingLevel = 1,
                HealingLevel = 1,
                AlchemyLevel = 1,
                TamingLevel = 1,
                GatheringLevel = 1,
            };
        }


        public void SendGameEventImmediately(GameEvent entity)
        {
            if (entity == null)
            {
                return;
            }

            if (eventRouter.TryRoute(entity))
            {
                return;
            }

            // to the streamer's newest connection only: a copy to every connection gave a reconnecting client the same
            // event twice
            var connection = tcpConnectionProvider.GetLatestConnection(entity.UserId);
            if (connection != null)
            {
                connection.Send(entity);
                return;
            }

            EnqueueGameEvent(entity);
        }

        public void EnqueueGameEvent(GameEvent entity)
        {
            if (entity == null)
            {
                return;
            }
            // a streamer on the v2 connection gets it through their session's numbered, acknowledged event log
            if (eventRouter.TryRoute(entity))
            {
                return;
            }

            // one queue per streamer (PendingGameEvents), delivered to their newest connection by the game loop: it
            // waits there while the client is disconnected, instead of being parked where nothing reads it, and is
            // never copied to two connections
            tcpConnectionProvider.GetPendingEvents(entity.UserId).Add(RavenNest.BusinessLogic.Extensions.ModelMapper.Map(entity));
        }


        private bool Filter(RavenNest.Models.ItemFilter itemFilter, MarketItem item)
        {
            if (itemFilter == ItemFilter.All)
                return true;

            return GetItemFilter(item.ItemId) == itemFilter;
        }

        private ItemFilter GetItemFilter(Guid itemId)
        {
            var item = GetItem(itemId);
            return GetItemFilter(item);
        }

        public static ItemFilter GetItemFilter(Item item)
        {
            return (ItemFilter)RavenNest.Models.ItemFilterExtensions.GetItemFilter(
                (RavenNest.Models.ItemCategory)item.Category,
                (RavenNest.Models.ItemType)item.Type);
        }

        public void Dispose()
        {
            logger.LogDebug("Disposing data store. Saving any unsaved changes...");
            this.Flush();
        }

        internal void SetEventServerNetworkStats(int threadId, long receiveMessageCount, double receiveRateKBps, long outMessageCount, double outRateKBps)
        {
            EventServerNetworkStats.ThreadId = threadId;
            EventServerNetworkStats.InMessageCount = receiveMessageCount;
            EventServerNetworkStats.InTrafficKBps = receiveRateKBps;
            EventServerNetworkStats.OutMessageCount = outMessageCount;
            EventServerNetworkStats.OutTrafficKBps = outRateKBps;
            EventServerNetworkStats.InSampleDateTime = DateTime.UtcNow;
        }

        internal void SetDeltaServerNetworkStats(int threadId, long receiveMessageCount, double receiveRateKBps, long outMessageCount, double outRateKBps)
        {
            DeltaServerNetworkStats.ThreadId = threadId;
            DeltaServerNetworkStats.InMessageCount = receiveMessageCount;
            DeltaServerNetworkStats.InTrafficKBps = receiveRateKBps;
            DeltaServerNetworkStats.OutMessageCount = outMessageCount;
            DeltaServerNetworkStats.OutTrafficKBps = outRateKBps;
            DeltaServerNetworkStats.InSampleDateTime = DateTime.UtcNow;
        }

        public readonly NetworkStats EventServerNetworkStats = new NetworkStats();
        public readonly NetworkStats DeltaServerNetworkStats = new NetworkStats();
    }

    public class NetworkStats
    {
        public int ThreadId { get; internal set; }
        public long InMessageCount { get; internal set; }
        public double InTrafficKBps { get; internal set; }
        public long OutMessageCount { get; internal set; }
        public double OutTrafficKBps { get; internal set; }
        public DateTime InSampleDateTime { get; internal set; }
    }

    public class DataSaveError
    {
    }

    #endregion


    public struct Ingredient
    {
        public Item Item;
        public int Amount;

        public static explicit operator Ingredient(Item item)
        {
            return new Ingredient
            {
                Item = item,
                Amount = 1
            };
        }

        public static Ingredient[] FromArray(Item[] i)
        {
            var ingr = new List<Ingredient>();
            var req = i.GroupBy(x => x.Id);
            foreach (var r in req)
            {
                ingr.Add(new Ingredient
                {
                    Amount = r.Count(),
                    Item = r.FirstOrDefault()
                });
            }
            return ingr.ToArray();
        }
    }
    public class ObsoleteItems
    {
        [Obsolete("Use Lionite Ore instead")] public Item Lionite;
        [Obsolete("Use Ethereum Ore instead")] public Item Ethereum;
        [Obsolete("Use Bronze Bar or Iron Bar instead")] public Item OreIngot;
        [Obsolete("Use Dragon Ore instead")] public Item DragonScale;
        [Obsolete("Use Iron Bar instead")] internal Item IronNugget;
        [Obsolete("Use Steel Bar instead")] internal Item SteelNugget;
        [Obsolete("Use Mithril Bar instead")] internal Item MithrilNugget;
        [Obsolete("Use Adamantite Bar instead")] internal Item AdamantiteNugget;
        [Obsolete("Use Rune Bar instead")] internal Item RuneNugget;
        [Obsolete("Use Phantom Bar instead")] internal Item PhantomCore;
        [Obsolete("Use Abraxas Bar instead")] internal Item AbraxasSpirit;
        [Obsolete("Use Ancient Bar instead")] internal Item AncientHeart;
        [Obsolete("Use Atlarus Bar instead")] internal Item AtlarusLight;

        [Obsolete] internal Item WoodPlank;


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsObsoleteItem(Item item)
        {
            return IsObsoleteItem(item.Id);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsObsoleteItem(Guid itemId)
        {
            return itemId == AbraxasSpirit.Id ||
                   itemId == AdamantiteNugget.Id ||
                   itemId == AncientHeart.Id ||
                   itemId == AtlarusLight.Id ||
                   itemId == DragonScale.Id ||
                   itemId == Ethereum.Id ||
                   itemId == IronNugget.Id ||
                   itemId == Lionite.Id ||
                   itemId == MithrilNugget.Id ||
                   itemId == OreIngot.Id ||
                   itemId == PhantomCore.Id ||
                   itemId == RuneNugget.Id ||
                   itemId == SteelNugget.Id;
        }
    }
    public class TypedItems
    {
        // Special Items
        public Item SantaHat;
        public Item SharkHat;
        public Item SamuraiHelmet;
        public Item LeprechaunHat;
        public Item FBIHat;
        public Item Crown;
        public Item DinosaurHat;
        public Item ChefHat;
        public Item CactusHat;
        public Item BunnyEars;
        public Item BeachHat;
        public Item BachelorHat;
        public Item Antlers;
        public Item BlackSantaHat;

        public Item FerryScroll;
        public Item Rope;
        public Item Sailcloth;
        public Item BoatHull;
        public Item Mast;
        public Item LargeHull;
        public Item Keel;
        public Item Canvas;
        public Item IronFittings;
        public Item Rowboat;
        // the tower's first town, Mossgate (the game's docs/tower-design.md): its people's quest chains give these
        public Item WardensThornband;
        public Item BrambleCharm;
        public Item HolyHandGrenade;
        // the tower's second town, Rimeholt (band 2, the Frozen Vault)
        public Item EmbersmithBand;
        public Item FrostbeardAmulet;
        public Item RubberDuck;

        // the tower's third town, Galewharf (band 3, the Storm Spire)
        public Item WindlassBand;
        public Item BottledLightning;
        public Item MadgarousLantern;
        public Item LenszelsLens;
        public Item TripsCompass;
        public Item AdmiralsSpyglass;
        public Item DustyTome;
        public Item PowderedWig;
        public Item WoollysBell;

        // the tower's fourth town, Lingerwick (band 4, the Dread Citadel)
        public Item MorrowsSignet;
        public Item WicksGhostlight;
        public Item LuckyWhisker;

        // the tower's fifth town, Bellowsend (band 5, the Emberforge Deeps)
        public Item BorinsOnlyRing;
        public Item DagnysRegulator;
        public Item PebblesPebble;

        // the tower's sixth town, Mistwillow (band 6, the Moonblossom Keep)
        public Item DaigosThumbRing;
        public Item OolongsJadeCharm;
        public Item BeckoningCat;

        // the tower's seventh town, Glimmerroot (band 7, the Starfall Court)
        public Item LiraelsSilverBand;
        public Item TobiasStarLocket;
        public Item PocketStar;

        // the tower's eighth town, Saltlantern (band 8, the Sunken Fleet)
        public Item MarensLampRing;
        public Item HaddocksSilverScale;
        public Item LetterFromTheSea;

        // the tower's ninth town, Longnoon (band 9, the Everlasting Noon)
        public Item TitusShadowRing;
        public Item NonasNightLocket;
        public Item TheFirstLamp;

        public Item FishingBoat;
        public Item Sloop;
        public Item Brigantine;
        public Item Galleon;
        public Item ExpMultiplierScroll;
        public Item RaidScroll;
        public Item DungeonScroll;
        public Item TowerBossScroll;

        // Woodcutting
        public Item Logs;
        public Item BristleLogs;
        public Item GlowbarkLogs;
        public Item MystwoodLogs;
        public Item SandriftLogs;
        public Item PineheartLogs;
        public Item EbonshadeLogs;
        public Item IronbarkLogs;
        public Item FrostbiteLogs;
        public Item DragonwoodLogs;
        public Item GoldwillowLogs;
        public Item ShadowoakLogs;
        public Item ElderwoodLogs;
        public Item CelestialLogs;
        public Item EtherealLogs;
        public Item ChronosLogs;
        public Item VoidheartLogs;

        // New drops for alchemy
        public Item Hearthstone;
        public Item WanderersGem;
        public Item IronEmblem;
        public Item KyoCrystal;
        public Item HeimRune;
        public Item AtriasFeather;
        public Item EldarasMark;
        public Item Realmstone;

        // tokens
        public Item ChristmasToken;
        /// <summary>The winter festival's snowball (2026-12-05): thrown at another player with !snowball, only for the fun.</summary>
        public Item Snowball;
        public Item HalloweenToken;
        public Item AbraxasToken;
        public Item RuneToken;

        // Gathering - Cooking
        public Item Water;
        public Item Mushroom;
        public Item BlackPepper;
        public Item Salt;
        public Item Yeast;

        // Gathering - Alchemy
        public Item Yarrow;
        public Item Hemp;
        public Item Sand;
        public Item Resin;


        public Item RedClover;
        public Item Comfrey;
        public Item Sage;
        public Item Mugwort;
        public Item Lavender;
        public Item Goldenrod;
        public Item Elderflower;
        public Item Wormwood;
        public Item Valerian;
        public Item Skullcap;
        public Item Chamomile;
        public Item LemonBalm;

        // Farming - Cooking
        public Item Wheat;
        public Item Tomato;
        public Item Milk;
        public Item Eggs;
        public Item Cabbage;
        public Item RawChicken;
        public Item RawChickenLeg;
        public Item RawPork;
        public Item RawBeef;
        public Item Potato;
        public Item Onion;
        public Item Cumin;
        public Item Coriander;
        public Item Paprika;
        public Item Turmeric;
        public Item Apple;
        public Item Carrots;
        public Item Garlic;
        public Item Grapes;
        public Item Truffle;

        // Fishing
        public Item RawSprat;
        public Item RawShrimp;
        public Item RawRedSeaBass;
        public Item RawBass;
        public Item RawPerch;
        public Item RawSalmon;
        public Item RawCrab;
        public Item RawLobster;
        public Item RawBlueLobster;
        public Item RawSwordfish;
        public Item RawPufferFish;
        public Item RawOctopus;
        public Item RawMantaRay;
        public Item RawKraken;
        public Item RawLeviathan;
        public Item RawPoseidonsGuardian;
        // the sea's own fish (own boats, phase 3)
        public Item RawMackerel;
        public Item Mackerel;
        public Item BurnedMackerel;
        public Item RawTuna;
        public Item Tuna;
        public Item BurnedTuna;
        public Item RawMarlin;
        public Item Marlin;
        public Item BurnedMarlin;
        public Item RawAnglerfish;
        public Item Anglerfish;
        public Item BurnedAnglerfish;
        public Item RawGiantSquid;
        public Item GiantSquid;
        public Item BurnedGiantSquid;
        public Item RawSeaSerpent;
        public Item SeaSerpent;
        public Item BurnedSeaSerpent;
        public Item MessageInABottle;
        public Item TreasureMap;
        public Item OldBoot;
        public Item Quackers;
        public Item PetRock;
        public Item BirdsNest;
        public Item LookalikePotato;
        public Item VeryGoodStick;
        public Item JudgesGavel;
        public Item TrippingPebble;

        /// <summary>An odd find by its name (OddFinds), or null.</summary>
        public Item OddFind(string name)
        {
            switch (name)
            {
                case RavenNest.BusinessLogic.Game.OddFinds.OldBoot: return OldBoot;
                case RavenNest.BusinessLogic.Game.OddFinds.Quackers: return Quackers;
                case RavenNest.BusinessLogic.Game.OddFinds.PetRock: return PetRock;
                case RavenNest.BusinessLogic.Game.OddFinds.BirdsNest: return BirdsNest;
                case RavenNest.BusinessLogic.Game.OddFinds.LookalikePotato: return LookalikePotato;
                case RavenNest.BusinessLogic.Game.OddFinds.VeryGoodStick: return VeryGoodStick;
                case RavenNest.BusinessLogic.Game.OddFinds.JudgesGavel: return JudgesGavel;
                case RavenNest.BusinessLogic.Game.OddFinds.TrippingPebble: return TrippingPebble;
                default: return null;
            }
        }
        public Item Banana;
        public Item GoldenBanana;
        public Item BananaBread;
        public Item BurnedBananaBread;
        public Item BananaSplit;
        public Item Mango;
        public Item SuuuuperJuicyMango;
        public Item MangoSmoothie;
        public Item MangoSalsa;
        public Item MangoTart;
        public Item BurnedMangoTart;
        public Item Bananarang;

        // Cooking
        public Item Flour;
        public Item Butter;
        public Item Sugar;
        public Item Cinnamon;
        public Item Cheese;
        public Item SpiceMix;
        public Item Ham;
        public Item Cacao;
        public Item GoldenLeaf;
        public Item Chocolate;
        public Item HotChocolate;

        // Cooking Recipes
        public Item RedWine;
        public Item HamSandwich;
        public Item RoastedChicken;
        public Item RoastBeef;
        public Item RoastedPork;
        public Item CookedChickenLeg;
        public Item Steak;
        public Item GrilledCheese;
        public Item ApplePie;
        public Item Bread;
        public Item Skewers;
        public Item ChocolateChipCookies;
        public Item GrandmasCookies;
        public Item BurnedGrilledCheese;
        public Item Prings;

        // Fish
        public Item Sprat;
        public Item Shrimp;
        public Item RedSeaBass;
        public Item Bass;
        public Item Perch;
        public Item Salmon;
        public Item Crab;
        public Item Lobster;
        public Item BlueLobster;
        public Item Swordfish;
        public Item PufferFish;
        public Item Octopus;
        public Item MantaRay;
        public Item Kraken;
        public Item LeviathansRoyalStew;
        public Item PoseidonsGuardianFeast;

        // Misc
        public Item BurnedChicken;
        public Item BurnedBeef;
        public Item BurnedPork;
        public Item BurnedChickenLeg;
        public Item BurnedSteak;
        public Item BurnedApplePie;
        public Item BurnedBread;
        public Item BurnedSkewers;
        public Item BurnedChocolateChipCookies;

        // Failed Fish Dishes
        public Item BurnedSprat;
        public Item BurnedShrimp;
        public Item BurnedRedSeaBass;
        public Item BurnedBass;
        public Item BurnedPerch;
        public Item BurnedSalmon;
        public Item BurnedCrab;
        public Item BurnedLobster;
        public Item BurnedBlueLobster;
        public Item BurnedSwordfish;
        public Item BurnedPufferFish;
        public Item BurnedOctopus;
        public Item BurnedMantaRay;
        public Item BurnedKraken;
        public Item MuddledLeviathanBroth;
        public Item RuinedGuardianDelight;

        // Alchemy Recipes
        public Item Paper;
        // public Item DragonwoodPaper; // maybe?

        public Item Vial;
        public Item String;
        public Item WoodPulp;

        public Item HealthPotion;
        public Item GreatHealthPotion;
        public Item RegenPotion;
        public Item DefensePotion;
        public Item GreatDefensePotion;
        public Item StrengthPotion;
        public Item GreatStrengthPotion;
        public Item MagicPotion;
        public Item GreatMagicPotion;
        public Item RangedPotion;
        public Item GreatRangedPotion;
        public Item HealingPotion;
        public Item GreatHealingPotion;


        public Item TomeOfHome;
        public Item TomeOfAway;
        public Item TomeOfIronhill;
        public Item TomeOfKyo;
        public Item TomeOfHeim;
        public Item TomeOfAtria;
        public Item TomeOfEldara;
        public Item TomeOfTeleportation;

        // Mining
        public Item Emerald;
        public Item Ruby;
        public Item Sapphire;
        public Item Topaz;
        public Item PhilosophersStone;

        public Item CopperOre;
        public Item TinOre;
        public Item IronOre;
        public Item Coal;
        public Item Silver;
        public Item Gold;
        public Item MithrilOre;
        public Item AdamantiteOre;
        public Item RuneOre;
        public Item DragonOre;
        public Item AbraxasOre;
        public Item PhantomOre;
        public Item LioniteOre;
        public Item EthereumOre;
        public Item AncientOre;
        public Item AtlarusOre;
        public Item Eldrium;

        // Crafting
        public Item BronzeBar;
        public Item IronBar;
        public Item SteelBar;
        public Item MithrilBar;
        public Item AdamantiteBar;
        public Item RuneBar;
        public Item DragonBar;
        public Item AbraxasBar;
        public Item PhantomBar;
        public Item LioniteBar;
        public Item EthereumBar;
        public Item AncientBar;
        public Item AtlarusBar;

        public Item ElderBronzeBar;
        public Item ElderIronBar;
        public Item ElderSteelBar;
        public Item ElderMithrilBar;
        public Item ElderAdamantiteBar;
        public Item ElderRuneBar;
        public Item ElderDragonBar;
        public Item ElderAbraxasBar;
        public Item ElderPhantomBar;
        public Item ElderLioniteBar;
        public Item ElderEthereumBar;
        public Item ElderAncientBar;
        public Item ElderAtlarusBar;

        public Item SilverBar;
        public Item GoldBar;

        // equipment

        public Item GoldRing;
        public Item EmeraldRing;
        public Item RubyRing;
        public Item DragonRing;
        public Item PhantomRing;

        public Item GoldAmulet;
        public Item EmeraldAmulet;
        public Item RubyAmulet;
        public Item DragonAmulet;
        public Item PhantomAmulet;

        public Item ArchersRing;
        public Item ArchersRingII;
        public Item ArchersRingIII;
        public Item ArchersRingIV;
        public Item MagesRing;
        public Item MagesRingII;
        public Item MagesRingIII;
        public Item MagesRingIV;
        public Item ArchmagesPendant;
        public Item KnightsEmblem;
        public Item OwlsEyeRing;
        public Item RingOfTheCelestial;
        public Item WarriorsMightRing;
        public Item WindcallersAmulet;
        public ItemPets Pets;
        public ItemSet
            Bronze, Iron, Steel, Black, Mithril, Adamantite, Rune, Dragon, Abraxas, Phantom,
            Lionsbane, Ether, Ancient, Atlarus, ElderBronze, ElderIron, ElderSteel, ElderBlack, ElderMithril,
            ElderAdamantite, ElderRune, ElderDragon, ElderAbraxas, ElderPhantom,
            ElderLionsbane, ElderEther, ElderAncient, ElderAtlarus;

        // halloween 2023 + new generic
        public Item RedTikiMask;
        public Item BlueTikiMask;
        public Item GreenTikiMask;
        public Item BanditMask;
        public Item BrownScarf;
        public Item GreenScarf;
    }

    public class ItemPets
    {
        // base pets
        public Item FoxPet;
        public Item DeerPet;
        public Item BearPet;
        public Item BlueOrbPet;
        public Item WolfPet;
        public Item GreenOrbPet;
        public Item PolarBearPet;
        public Item RedOrbPet;
        public Item RedPandaPet;
        public Item MonkeyPet;

        // redeemable (Loyalty points)
        public Item DiscoRavenPet;
        public Item BaconRavenPet;
        public Item DiamondRavenPet;
        public Item TurdRavenPet;
        public Item RavenPet;
        public Item Rajah;

        public Item BlackRavenPet;

        // redeemable (halloween)
        public Item GhostPet;
        public Item BatPet;
        public Item PumpkinPet;
        public Item SpiderPet;
        public Item WerewolfPet;
        public Item YetiPet;
        public Item Ghoul;
        public Item Mummy;
        public Item DarkMummy;
        public Item Skeleton;
        public Item Goatman;
        public Item Reaper;
        public Item DarkWitch;
        public Item PurpleWitch;
        public Item RedWitch;

        // redeemable (christmas)
        public Item GreenSantaMetalon;
        public Item BlackSantaRaven;
        public Item MagicSantaRaven;
        public Item PurpleSantaMetalon;
        public Item RedSantaMetalon;
        public Item SantaRaven;

        // new december 2023
        public Item OctopusPet;
        public Item SantaOctopus;
        public Item PspspsCat;
        public Item PspspsCatBeige;
        public Item PspspsCatBlack;
        public Item PspspsCatCream;
        public Item PspspsCatMiKe;
        public Item PspspsCatOrange;
        public Item PspspsCatRaccoon;
        public Item PspspsCatSiamese;
        public Item PspspsCatWhite;

        public Item SantaRaccoon;
        /// <summary>The winter festival chain's reward (QuestChains "sleigh"): a reindeer calf whose nose glows.</summary>
        public Item ReindeerCalf;
        public Item Raccoon;
        public Item BabyRaccoon;
        public Item BrownRaccoon;
        public Item MagicRaccoon;
    }

    public class ItemSet
    {
        public Item Boots;
        public Item Gloves;
        public Item Sword;
        public Item Helmet;
        public Item Bow;
        public Item Staff;
        public Item TwoHandedSword;
        public Item TwoHandedAxe;
        public Item Spear;
        public Item Axe;
        public Item Katana;
        public Item Leggings;
        public Item Chest;
        public Item Shield;
    }
}
