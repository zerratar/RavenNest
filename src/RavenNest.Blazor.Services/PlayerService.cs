using Microsoft.AspNetCore.Http;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Extended;
using RavenNest.BusinessLogic.Game;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace RavenNest.Blazor.Services
{
    public class PlayerService : RavenNestService
    {
        private readonly GameData gameData;
        private readonly PlayerManager playerManager;
        private readonly AdminManager adminManager;
        private readonly GemManager gemManager;
        private readonly Microsoft.Extensions.Logging.ILogger<PlayerService> logger;

        public PlayerService(
            GameData gameData,
            PlayerManager playerManager,
            AdminManager adminManager,
            GemManager gemManager,
            IHttpContextAccessor accessor,
            SessionInfoProvider sessionInfoProvider,
            Microsoft.Extensions.Logging.ILogger<PlayerService> logger)
            : base(accessor, sessionInfoProvider)
        {
            this.gameData = gameData;
            this.playerManager = playerManager;
            this.adminManager = adminManager;
            this.gemManager = gemManager;
            this.logger = logger;
        }

        public TrainingSkill GetTrainingSkill(RavenNest.Models.CharacterState state)
        {
            if (string.IsNullOrEmpty(state.Task))
            {
                return null;
            }

            if (!state.InDungeon && string.IsNullOrEmpty(state.Island))
            {
                return null; // we are sailing
            }

            if (state.Task.ToLower() == "fighting" || state.Task == "healing")
            {
                return new TrainingSkill { Name = state.TaskArgument };
            }

            var lower = state.Task.ToLower();
            var arg = state.TaskArgument?.ToLower();
            if (string.IsNullOrEmpty(arg) || arg == lower)
            {
                return new TrainingSkill { Name = state.Task };
            }

            return new TrainingSkill { Name = state.Task, ItemName = arg, IsCollectingItem = true };
        }

        public void MakeNameMatchUsername(WebsitePlayer player)
        {
            player.Name = player.UserName;
            var character = gameData.GetCharacter(player.Id);
            character.Name = player.UserName;
        }

        public void SetActiveCharacter(WebsitePlayer player)
        {
            var session = GetSession();
            sessionInfoProvider.SetActiveCharacter(session, player.Id);
        }
        public void SetActiveCharacter(WebsiteAdminPlayer player)
        {
            var session = GetSession();
            sessionInfoProvider.SetActiveCharacter(session, player.Id);
        }

        public void Kick(WebsiteAdminPlayer player)
        {
            adminManager.KickPlayer(player.Id);
            player.SessionInfo = null;
            player.SessionName = null;
        }

        public void AddToMySession(WebsiteAdminPlayer player)
        {
            var session = GetSession();
            var gameSession = gameData.GetSessionByUserId(session.UserId);
            if (gameSession != null)
            {
                var character = gameData.GetCharacter(player.Id);
                var owner = gameData.GetUser(gameSession.UserId);
                playerManager.SendPlayerAddToSession(character, gameSession);

                player.SessionInfo = new CharacterSessionInfo
                {
                    OwnerDisplayName = Utility.SanitizeUserName(owner.DisplayName, owner.UserName),
                    OwnerUserName = owner.UserName,
                    OwnerUserId = owner.Id,
                };

                player.SessionName = owner.UserName;
            }
        }

        public Task<bool> UpdatePlayerSkillAsync(Guid characterId, string skillName, int level, float levelProgress)
        {
            return playerManager.UpdatePlayerSkillAsync(characterId, skillName, level, levelProgress);
        }

        public void UpdatePlayerIdentifier(Guid characterId, string identifier)
        {
            var c = gameData.GetCharacter(characterId);
            if (c != null)
            {
                c.Identifier = identifier;
            }
        }

        public int GetCombatLevel(WebsitePlayer player)
        {
            return (int)(((player.Skills.AttackLevel + player.Skills.DefenseLevel + player.Skills.HealthLevel + player.Skills.StrengthLevel) / 4f) +
                   ((player.Skills.RangedLevel + player.Skills.MagicLevel + player.Skills.HealingLevel) / 8f));
        }

        public int GetCombatLevel(Player player)
        {
            return (int)(((player.Skills.AttackLevel + player.Skills.DefenseLevel + player.Skills.HealthLevel + player.Skills.StrengthLevel) / 4f) +
                   ((player.Skills.RangedLevel + player.Skills.MagicLevel + player.Skills.HealingLevel) / 8f));
        }

        public bool SendToCharacter(Guid characterId, RavenNest.Models.UserBankItem item)
        {
            return playerManager.SendToCharacter(characterId, item, item.Amount);
        }
        public bool SendToCharacter(Guid characterId, RavenNest.Models.UserBankItem item, long amount)
        {
            amount = Math.Clamp(amount, 1, item.Amount);
            return playerManager.SendToCharacter(characterId, item, amount);
        }

        public WebsitePlayer SendToCharacter(Guid characterId, Guid otherCharacterId, RavenNest.Models.InventoryItem item, long amount)
        {
            playerManager.SendToCharacter(characterId, otherCharacterId, item, amount);
            return playerManager.GetWebsitePlayer(characterId);
        }

        public WebsitePlayer SellToVendor(Guid characterId, RavenNest.Models.InventoryItem item, long amount)
        {
            playerManager.SellItemToVendor(characterId, item, amount);
            return playerManager.GetWebsitePlayer(characterId);
        }

        public WebsitePlayer SellToVendor(Guid characterId, ItemFilter filter, IReadOnlyList<RavenNest.Models.InventoryItem> items)
        {
            if (playerManager.SellItemToVendor(characterId, filter, items))
            {
                return playerManager.GetWebsitePlayer(characterId);
            }
            return null;
        }

        /// <summary>
        ///     Buys from the vendor's stock for one of the signed in user's own characters.
        /// </summary>
        /// <remarks>
        ///     Ownership is checked here rather than trusted from the page. The character id
        ///     arrives from the browser, and without this check anyone could spend another
        ///     player's coins by sending a different one.
        /// </remarks>
        public RavenNest.BusinessLogic.Game.VendorBuyResult BuyFromVendor(Guid characterId, Guid itemId, long amount)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated)
            {
                return RavenNest.BusinessLogic.Game.VendorBuyResult.Failed("You need to be signed in to buy anything.");
            }

            var character = gameData.GetCharacter(characterId);
            if (character == null || character.UserId != session.UserId)
            {
                return RavenNest.BusinessLogic.Game.VendorBuyResult.Failed("That character does not belong to you.");
            }

            return playerManager.BuyFromVendor(characterId, itemId, amount);
        }

        public WebsitePlayer SendToStash(Guid characterId, ItemFilter filter)
        {
            playerManager.SendToStash(characterId, filter);
            return playerManager.GetWebsitePlayer(characterId);
        }

        public WebsitePlayer SendToStash(Guid characterId, RavenNest.Models.InventoryItem item, long amount)
        {
            playerManager.SendToStash(characterId, item, amount);
            return playerManager.GetWebsitePlayer(characterId);
        }

        public WebsitePlayer RemoveTransmogrification(Guid characterId, RavenNest.Models.InventoryItem item)
        {
            playerManager.RemoveTransmogrification(characterId, item);
            return playerManager.GetWebsitePlayer(characterId);
        }

        public WebsitePlayer AddTransmogrification(Guid characterId, RavenNest.Models.InventoryItem targetItem, Guid transmogrifactionItemId)
        {
            playerManager.AddTransmogrification(characterId, targetItem, transmogrifactionItemId);
            return playerManager.GetWebsitePlayer(characterId);
        }
        public WebsitePlayer UnequipItem(Guid characterId, RavenNest.Models.InventoryItem item)
        {
            playerManager.UnequipItem(characterId, item);
            return playerManager.GetWebsitePlayer(characterId);
        }

        public WebsitePlayer EquipItem(Guid characterId, RavenNest.Models.InventoryItem item)
        {
            playerManager.EquipItem(characterId, item);
            return playerManager.GetWebsitePlayer(characterId);
        }

        /// <summary>
        ///     Puts one of the character's enchanted gems into a socket (1 based) of one of its items, as !socket does
        ///     in the game. Only for the signed-in user's own character.
        /// </summary>
        /// <remarks>
        ///     Socketing over a gem usually destroys the old one, so the first call answers NeedsConfirm with that gem
        ///     and the chance to keep it, and changes nothing. It is done when called again with
        ///     <paramref name="confirmedGem"/> set to the gem that was shown (its item id), and only while that gem is
        ///     still the one in the socket. A character in a running game works too: the game hears of the change
        ///     through the inventory feed, like every other inventory change made here.
        /// </remarks>
        public GemChange SocketGem(Guid characterId, Guid inventoryItemId, int kind, int tier, int socket, Guid? confirmedGem)
        {
            var refused = OwnCharacter(characterId, out var userId);
            if (refused != null) return new GemChange { Refused = refused, ItemId = inventoryItemId };

            var result = gemManager.SocketForOwner(userId, characterId, inventoryItemId, kind, tier, socket, confirmedGem, out var itemId);
            return new GemChange { Result = result, ItemId = itemId, Player = playerManager.GetWebsitePlayer(characterId) };
        }

        /// <summary>
        ///     Takes the gem out of a socket (1 based) of one of the character's items, as !unsocket does in the game.
        ///     Only for the signed-in user's own character. The first call answers NeedsConfirm with the gem and the
        ///     chance to keep it; see <see cref="SocketGem"/> for <paramref name="confirmedGem"/>.
        /// </summary>
        public GemChange UnsocketGem(Guid characterId, Guid inventoryItemId, int socket, Guid? confirmedGem)
        {
            var refused = OwnCharacter(characterId, out var userId);
            if (refused != null) return new GemChange { Refused = refused, ItemId = inventoryItemId };

            var result = gemManager.UnsocketForOwner(userId, characterId, inventoryItemId, socket, confirmedGem, out var itemId);
            return new GemChange { Result = result, ItemId = itemId, Player = playerManager.GetWebsitePlayer(characterId) };
        }

        /// <summary>The chance (0 to 1) this character has to keep a gem taken out of a socket; 0 for an unknown character.</summary>
        public double GetGemKeepChance(Guid characterId)
        {
            var character = gameData.GetCharacter(characterId);
            return character == null ? 0 : gemManager.KeepChance(character);
        }

        // Null when the character is the signed-in user's own, otherwise why not. Checked here as well as on the
        // page: the character id arrives from the browser.
        private string OwnCharacter(Guid characterId, out Guid userId)
        {
            userId = Guid.Empty;
            var session = GetSession();
            if (session == null || !session.Authenticated || session.UserId == Guid.Empty)
            {
                return "You need to be signed in to change gems.";
            }

            var character = gameData.GetCharacter(characterId);
            if (character == null || character.UserId != session.UserId)
            {
                return "That character does not belong to you.";
            }

            userId = session.UserId;
            return null;
        }

        /// <summary>
        ///     Adds an item to a character's inventory.
        ///
        ///     <see cref="PlayerManager"/>.AddItem has always taken an amount. This dropped it and
        ///     always passed one, so granting a hundred of something meant a hundred clicks.
        /// </summary>
        /// <summary>
        ///     Puts an item into a character's inventory. Administrators only.
        /// </summary>
        /// <remarks>
        ///     The check is here rather than only on the button that calls it. Both callers are
        ///     admin pages and the button is drawn only for administrators, so on Blazor Server
        ///     there is no event to raise without it, but a permission that lives in the markup is
        ///     one restructure away from being lost: this method exists because the button was
        ///     moved into the wrong branch and disappeared. The service is where the rule belongs.
        /// </remarks>
        public WebsitePlayer AddItem(Guid characterId, RavenNest.Models.Item item, int amount = 1)
        {
            var session = GetSession();
            if (session == null || !session.Administrator)
            {
                return null;
            }

            playerManager.AddItem(characterId, item.Id, Math.Max(1, amount));
            return playerManager.GetWebsitePlayer(characterId);
        }
        /// <summary>
        ///     When this character's enchanting cooldown ends, or null when it is not on one.
        ///
        ///     Enchanting is gated by the clan's Enchanting skill and by a per character cooldown,
        ///     and neither has ever appeared on the website: the only way to find out whether you
        ///     could enchant again was to try it in game.
        ///
        ///     This used to be wrapped in a try/catch because
        ///     <see cref="GameData.GetEnchantmentCooldown"/> dereferenced both the Enchanting skill
        ///     definition and the clan's row for it without checking either, so a clan that had not
        ///     touched enchanting threw rather than returning null. That is fixed at the source, and
        ///     with it the two game facing callers in PlayerManager that had the same crash for a
        ///     character with no clan, so the catch is gone: it would only hide a real fault now.
        /// </summary>
        public DateTime? GetEnchantmentCooldownEnd(Guid characterId)
        {
            var cooldown = gameData.GetEnchantmentCooldown(characterId);
            if (cooldown == null || cooldown.CooldownEnd <= DateTime.UtcNow)
                return null;

            return cooldown.CooldownEnd;
        }

        public Task DeletePlayerAsync(Guid characterId)
        {
            return playerManager.DeletePlayer(characterId);
        }

        public Task<bool> ResetPlayerSkillsAsync(Guid characterId)
        {
            return playerManager.ResetPlayerSkillsAsync(characterId);
        }

        /// <summary>
        ///     Frees a character the server still believes is in a session.
        /// </summary>
        /// <remarks>
        ///     This only checked that somebody was signed in. It never checked whose character it
        ///     was, so any signed in user could unstuck any character whose id they knew, which
        ///     pulls somebody out of the stream they are playing in. The page hid the button behind
        ///     an administrator check and the service did not, which is the wrong way round: hiding
        ///     a button is a courtesy, refusing the call is the rule.
        ///
        ///     <para>
        ///     It now needs an administrator, or your own character. That second half is slightly
        ///     wider than the page, which is administrators only, and is the obvious shape of
        ///     "unstuck my character". Say the word and it becomes administrators alone; either way
        ///     it is far tighter than anybody holding an id.
        ///     </para>
        /// </remarks>
        public async Task<bool> UnstuckPlayerAsync(Guid fromCharacterId)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return false;

            if (!session.Administrator)
            {
                var character = gameData.GetCharacter(fromCharacterId);
                if (character == null || character.UserId != session.UserId) return false;
            }

            return await playerManager.UnstuckPlayerAsync(fromCharacterId);
        }

        public async Task<bool> CloneSkillsAndStateToMainAsync(Guid fromCharacterId)
        {
            var session = GetSession();
            if (session == null) return false;
            var mainCharacter = gameData.GetCharacterByUserId(session.UserId);
            if (mainCharacter == null) return false;
            return await playerManager.CloneSkillsAndStateAsync(fromCharacterId, mainCharacter.Id);
        }

        public async Task<WebsitePlayer> GetPlayerAsync(Guid characterId)
        {
            return await Task.Run(() =>
            {
                return playerManager.GetWebsitePlayer(characterId);
            });
        }
        public async Task<WebsitePlayer> GetMyPlayerByIndexAsync(int index)
        {
            return await Task.Run(() =>
            {
                var session = GetSession();
                var userId = session.UserId;
                return playerManager.GetWebsitePlayer(userId, index.ToString());
            });
        }

        public long GetCoins(Guid userId)
        {
            var user = gameData.GetUser(userId);
            if (user == null) return 0;
            var resx = gameData.GetResources(user.Resources.GetValueOrDefault());
            if (resx == null) return 0;
            return (long)resx.Coins;
        }

        /// <summary>
        /// Administrators: sets an account's coins (a refund, a correction). The server holds them in memory, so this
        /// takes effect at once, is saved with the next save and reaches a running game within a minute (the coin
        /// resend, dd7fa2c1); no restart. Changing the database row instead was overwritten by the server's copy.
        /// Logged with who, whose and the amounts. Returns the coins now, or null when not allowed or not found.
        /// </summary>
        public long? SetCoins(Guid userId, long coins)
        {
            var session = GetSession();
            if (session == null || !session.Administrator) return null;
            var user = gameData.GetUser(userId);
            var resx = user?.Resources != null ? gameData.GetResources(user.Resources.Value) : null;
            if (resx == null) return null;
            var before = (long)resx.Coins;
            resx.Coins = Math.Max(0, coins);
            Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(logger, $"Admin {session.UserName} set the coins of {user.UserName} ({user.Id}) from {before} to {(long)resx.Coins}.");
            return (long)resx.Coins;
        }

        public long GetMyCoins()
        {
            var session = GetSession();
            if (session == null) return 0;

            var user = gameData.GetUser(session.UserId);
            if (user == null) return 0;

            var resx = gameData.GetResources(user.Resources.GetValueOrDefault());
            if (resx == null) return 0;

            return (long)resx.Coins;
        }

        /// <summary>The signed-in account's auto join spending and patron perk (layout: AutoJoinSpending.Status).</summary>
        public long[] GetAutoJoinStatus()
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return null;
            return playerManager.AutoJoinSpending.Status(session.UserId);
        }

        /// <summary>Sets the signed-in account's own daily auto join limit (null for none) and returns the new status.</summary>
        public long[] SetAutoJoinLimit(long? limit)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return null;
            playerManager.AutoJoinSpending.SetLimit(session.UserId, limit);
            return playerManager.AutoJoinSpending.Status(session.UserId);
        }

        /// <summary>A deleted character the signed-in player can still restore, for the characters page.</summary>
        public sealed class DeletedCharacterInfo
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
            public int CombatLevel { get; set; }
            public DateTime Deleted { get; set; }
            public DateTime RemovedAt { get; set; }
        }

        /// <summary>What deleting one of my characters would do, or null when it is not mine.</summary>
        public PlayerManager.CharacterDeletePreview PreviewDeleteMyCharacter(Guid characterId)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return null;
            return playerManager.PreviewCharacterDelete(session.UserId, characterId);
        }

        public CharacterDeleteResult DeleteMyCharacter(Guid characterId, string typedName)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return CharacterDeleteResult.NotYours;
            var result = playerManager.DeleteCharacter(session.UserId, characterId, typedName);
            if (result == CharacterDeleteResult.Done && session.ActiveCharacterId == characterId)
                sessionInfoProvider.SetActiveCharacter(session, null);
            return result;
        }

        public CharacterDeleteResult RestoreMyCharacter(Guid characterId)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return CharacterDeleteResult.NotYours;
            return playerManager.RestoreCharacter(session.UserId, characterId);
        }

        public sealed class CharacterSlotInfo
        {
            public int Slots { get; set; }
            public int Active { get; set; }
            public HashSet<Guid> Stored { get; set; } = new();
            public HashSet<Guid> InStream { get; set; } = new();
            public TimeSpan? Cooldown { get; set; }
            public TimeSpan CooldownLength { get; set; }
        }

        /// <summary>Active slots, which characters are stored, and the swap cooldown, for the characters page.</summary>
        public CharacterSlotInfo GetMyCharacterSlots()
        {
            var info = new CharacterSlotInfo();
            var session = GetSession();
            if (session == null || !session.Authenticated) return info;
            playerManager.EnforceActiveSlots(session.UserId);
            var chars = gameData.GetCharactersByUserId(session.UserId) ?? Array.Empty<DataModels.Character>();
            info.Slots = playerManager.ActiveSlots(session.UserId);
            info.Active = PlayerManager.CountActive(chars);
            foreach (var c in chars)
            {
                if (c.Stored != null) info.Stored.Add(c.Id);
                if (c.UserIdLock != null) info.InStream.Add(c.Id);
            }
            info.Cooldown = playerManager.SwapCooldownLeft(session.UserId);
            info.CooldownLength = PlayerManager.SwapCooldown;
            return info;
        }

        public CharacterSwapResult StoreMyCharacter(Guid characterId)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return CharacterSwapResult.NotYours;
            return playerManager.StoreCharacter(session.UserId, characterId);
        }

        public CharacterSwapResult ActivateMyCharacter(Guid characterId)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return CharacterSwapResult.NotYours;
            return playerManager.ActivateCharacter(session.UserId, characterId);
        }

        public IReadOnlyList<DeletedCharacterInfo> GetMyDeletedCharacters()
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return Array.Empty<DeletedCharacterInfo>();
            return playerManager.GetDeletedCharacters(session.UserId)
                .Select(c =>
                {
                    var skills = gameData.GetCharacterSkills(c.SkillsId);
                    return new DeletedCharacterInfo
                    {
                        Id = c.Id,
                        Name = c.Name,
                        CombatLevel = skills != null ? (int)(((skills.AttackLevel + skills.DefenseLevel + skills.HealthLevel + skills.StrengthLevel) / 4f) + ((skills.RangedLevel + skills.MagicLevel + skills.HealingLevel) / 8f)) : 3,
                        Deleted = c.Deleted.Value,
                        RemovedAt = c.Deleted.Value + GameData.DeletedCharacterHold
                    };
                })
                .Where(x => x.RemovedAt > DateTime.UtcNow)
                .ToList();
        }

        public async Task<IReadOnlyList<WebsitePlayer>> GetMyPlayersAsync()
        {
            return await Task.Run(() =>
            {
                var session = GetSession();
                var userId = session.UserId;
                return playerManager.GetWebsitePlayers(userId);
            });
        }

        public async Task<PagedCollection<WebsiteAdminPlayer>> GetPlayerPageAsync(string search, int pageIndex, int pageSize)
        {
            var players = await SearchForWebsiteAdminPlayersAsync(search, false, true);
            var pageItems = players.Skip(pageSize * pageIndex).Take(pageSize).ToList();
            return new PagedCollection<WebsiteAdminPlayer>(pageItems, players.Count);
        }

        public Task<IReadOnlyList<Player>> SearchForPlayersAsync(string searchText)
        {
            return SearchForPlayersAsync(searchText, false);
        }
        public async Task<IReadOnlyList<Player>> SearchForPlayersAsync(string searchText, bool ignoreClanInvitedPlayers = true, bool allOnEmptySearch = false)
        {
            return await Task.Run(() =>
            {
                IEnumerable<Player> players = playerManager.GetPlayers();
                if (ignoreClanInvitedPlayers)
                {
                    var session = GetSession();
                    var user = gameData.GetUser(session.UserId);
                    if (user == null)
                        return new List<Player>();

                    var clan = gameData.GetClanByOwner(user.Id);
                    players = players.Where(x => x.Clan == null &&
                        gameData.GetClanInvitesByCharacter(x.Id).All(y => y.ClanId != clan.Id));
                }

                if (string.IsNullOrEmpty(searchText))
                {
                    if (allOnEmptySearch)
                        return players.AsList();

                    return new List<Player>();
                }

                var list = new List<Player>();
                foreach (var player in players)
                {
                    if (player.UserName.Contains(searchText, System.StringComparison.OrdinalIgnoreCase) || player.Name.Contains(searchText, System.StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(player);
                    }
                    else
                    {
                        foreach (var access in gameData.GetUserAccess(player.UserId))
                        {
                            // this could lead to wrong account being mapped to a specific player if two different accounts cross platforms have the same username or id.
                            if (access.PlatformId.Contains(searchText, System.StringComparison.OrdinalIgnoreCase) || access.PlatformUsername.Contains(searchText, System.StringComparison.OrdinalIgnoreCase))
                            {
                                list.Add(player);
                                break;
                            }
                        }
                    }
                }
                return list;
            });
        }

        public async Task<IReadOnlyList<WebsiteAdminPlayer>> SearchForWebsiteAdminPlayersAsync(string searchText, bool ignoreClanInvitedPlayers = true, bool allOnEmptySearch = false)
        {
            return await Task.Run(() =>
            {
                var empty = (IReadOnlyList<WebsiteAdminPlayer>)Array.Empty<WebsiteAdminPlayer>();
                IEnumerable<WebsiteAdminPlayer> players = playerManager.GetWebsiteAdminPlayers();
                if (ignoreClanInvitedPlayers)
                {
                    var session = GetSession();
                    var user = gameData.GetUser(session.UserId);
                    if (user == null)
                        return empty;

                    var clan = gameData.GetClanByOwner(user.Id);
                    players = players.Where(x => x.Clan == null &&
                        gameData.GetClanInvitesByCharacter(x.Id).All(y => y.ClanId != clan.Id));
                }

                if (string.IsNullOrEmpty(searchText))
                {
                    if (allOnEmptySearch)
                        return players.AsList();

                    return empty;
                }

                var list = new List<WebsiteAdminPlayer>();
                foreach (var player in players)
                {
                    if (player.UserName.Contains(searchText, System.StringComparison.OrdinalIgnoreCase) || player.Name.Contains(searchText, System.StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(player);
                    }
                    else
                    {
                        foreach (var access in gameData.GetUserAccess(player.UserId))
                        {
                            // this could lead to wrong account being mapped to a specific player if two different accounts cross platforms have the same username or id.
                            if (access.PlatformId.Contains(searchText, System.StringComparison.OrdinalIgnoreCase) || access.PlatformUsername.Contains(searchText, System.StringComparison.OrdinalIgnoreCase))
                            {
                                list.Add(player);
                                break;
                            }
                        }
                    }
                }
                return list;
            });
        }
    }

    public class TrainingSkill
    {
        public string Name { get; set; }
        public bool IsCollectingItem { get; set; }
        public string ItemName { get; set; }
    }

    /// <summary>What a gem action on the website did (<see cref="PlayerService.SocketGem"/>, <see cref="PlayerService.UnsocketGem"/>).</summary>
    public class GemChange
    {
        /// <summary>Why it was refused before the gem rules were asked (not signed in, not your character); null otherwise.</summary>
        public string Refused { get; set; }

        /// <summary>What the gem rules answered; null when refused.</summary>
        public GemResult Result { get; set; }

        /// <summary>The character as it is now, changed or not; null when refused.</summary>
        public WebsitePlayer Player { get; set; }

        /// <summary>The stack that is the item now: socketing one of a stack of more splits it off as a new stack.</summary>
        public Guid ItemId { get; set; }
    }
}
