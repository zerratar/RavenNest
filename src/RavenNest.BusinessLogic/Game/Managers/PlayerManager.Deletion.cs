using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Net;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>What a delete or restore from the website came to.</summary>
    public enum CharacterDeleteResult
    {
        Done,
        NotFound,
        NotYours,
        NameMismatch,
        AlreadyDeleted,
        NotDeleted,
        HoldOver,
        NoFreeSlot,
        Failed
    }

    /// <summary>
    ///     Players delete their own characters from the website (docs/kick-and-linked-accounts-design.md in the game repo,
    ///     section 4). Everything the character carries goes to the account's stash, except Legendaries, which never leave
    ///     the character that found them. The character is held for <see cref="GameData.DeletedCharacterHold"/> and can be
    ///     restored in that time; meanwhile GameData treats it as gone (no joining, no hiscores, its slot free). After the
    ///     hold the server removes it for good (<see cref="PurgeDeletedCharacters"/>).
    /// </summary>
    public partial class PlayerManager
    {
        /// <summary>What deleting a character would do, for the website to show before the player confirms.</summary>
        public sealed class CharacterDeletePreview
        {
            public int ItemStacks { get; set; }
            public int MarketListings { get; set; }
            public bool InGame { get; set; }
            public string InStream { get; set; }
            public bool InClan { get; set; }
            /// <summary>Names of the Legendaries it carries: they stay with it and are lost with it after the hold.</summary>
            public List<string> Legendaries { get; set; } = new List<string>();
        }

        public CharacterDeletePreview PreviewCharacterDelete(Guid userId, Guid characterId)
        {
            var c = gameData.GetCharacter(characterId);
            if (c == null || c.UserId != userId) return null;
            var preview = new CharacterDeletePreview();
            foreach (var i in gameData.GetAllPlayerItems(c.Id) ?? Array.Empty<DataModels.InventoryItem>())
            {
                if (RavenNest.Combat.Legendary.IsLegendary(i.ItemId))
                    preview.Legendaries.Add(gameData.GetItem(i.ItemId)?.Name ?? i.Name ?? "Legendary");
                else
                    preview.ItemStacks++;
            }
            preview.MarketListings = gameData.GetMarketItems().Count(x => x.SellerCharacterId == c.Id);
            if (c.UserIdLock != null)
            {
                var session = gameData.GetSessionByUserId(c.UserIdLock.Value, false);
                if (session != null)
                {
                    preview.InGame = true;
                    preview.InStream = gameData.GetUser(session.UserId)?.UserName;
                }
            }
            preview.InClan = gameData.GetClanMembership(c.Id) != null;
            return preview;
        }

        /// <summary>
        ///     Deletes one of the player's own characters. <paramref name="typedName"/> is the name the player typed to
        ///     confirm, which must be the character's.
        /// </summary>
        public CharacterDeleteResult DeleteCharacter(Guid userId, Guid characterId, string typedName)
        {
            var c = gameData.GetCharacterIncludingDeleted(characterId);
            if (c == null) return CharacterDeleteResult.NotFound;
            if (c.UserId != userId) return CharacterDeleteResult.NotYours;
            if (c.Deleted != null) return CharacterDeleteResult.AlreadyDeleted;
            if (!string.Equals((typedName ?? "").Trim(), c.Name, StringComparison.OrdinalIgnoreCase)) return CharacterDeleteResult.NameMismatch;

            // its marketplace listings come back (into its inventory, then with the rest to the stash); one that cannot
            // come back stops the delete rather than being lost with the character
            foreach (var listing in gameData.GetMarketItems().Where(x => x.SellerCharacterId == c.Id).ToList())
            {
                if (!ReturnMarketplaceItem(listing))
                {
                    logger.LogError("Deleting " + c.Name + " (" + c.Id + ") stopped: its marketplace listing " + listing.Id + " could not come back.");
                    return CharacterDeleteResult.Failed;
                }
            }

            // out of the stream it plays in, so the game stops saving it
            TakeOutOfGame(c, c.Name + " was deleted by its player.");

            var stashed = 0;
            var kept = 0;
            foreach (var item in (gameData.GetAllPlayerItems(c.Id) ?? Array.Empty<DataModels.InventoryItem>()).ToList())
            {
                if (RavenNest.Combat.Legendary.IsLegendary(item.ItemId))
                {
                    kept++;
                    continue;
                }
                item.Equipped = false;
                gameData.SendToStash(item);
                stashed++;
            }

            var membership = gameData.GetClanMembership(c.Id);
            if (membership != null) gameData.Remove(membership);
            foreach (var invite in (gameData.GetClanInvitesByCharacter(c.Id) ?? Array.Empty<CharacterClanInvite>()).ToList())
                if (invite != null) gameData.Remove(invite);

            c.Deleted = DateTime.UtcNow;
            gameData.CharacterHoldChanged();
            inventoryProvider.Forget(c.Id);

            logger.LogInformation("Character " + c.Name + " (" + c.Id + ", slot " + c.CharacterIndex + ") deleted by its player: " +
                stashed + " stacks to the stash, " + kept + " Legendaries kept with it.");
            return CharacterDeleteResult.Done;
        }

        /// <summary>
        ///     Brings back a deleted character within its hold. Its things stay in the stash. It comes back stored when the
        ///     active slots are full; it takes its old slot number unless a newer character has it.
        /// </summary>
        public CharacterDeleteResult RestoreCharacter(Guid userId, Guid characterId)
        {
            var c = gameData.GetCharacterIncludingDeleted(characterId);
            if (c == null) return CharacterDeleteResult.NotFound;
            if (c.UserId != userId) return CharacterDeleteResult.NotYours;
            if (c.Deleted == null) return CharacterDeleteResult.NotDeleted;
            if (DateTime.UtcNow - c.Deleted.Value >= GameData.DeletedCharacterHold) return CharacterDeleteResult.HoldOver;

            var live = gameData.GetCharactersByUserId(userId) ?? Array.Empty<Character>();
            if (live.Any(x => x.CharacterIndex == c.CharacterIndex)) c.CharacterIndex = FreeCharacterIndex(live);

            // back as active if there is an active slot for it, stored otherwise (it can be swapped in later)
            c.Stored = CountActive(live) >= ActiveSlots(userId) ? DateTime.UtcNow : null;

            c.Deleted = null;
            gameData.CharacterHoldChanged();
            inventoryProvider.Forget(c.Id);
            logger.LogInformation("Character " + c.Name + " (" + c.Id + ") restored by its player, slot " + c.CharacterIndex + ".");
            return CharacterDeleteResult.Done;
        }

        /// <summary>The deleted characters an account can still restore.</summary>
        public IReadOnlyList<Character> GetDeletedCharacters(Guid userId) => gameData.GetDeletedCharacters(userId);

        /// <summary>Removes for good every deleted character whose hold is over. The number removed.</summary>
        public int PurgeDeletedCharacters()
        {
            var expired = gameData.GetExpiredDeletedCharacters(DateTime.UtcNow);
            foreach (var c in expired)
            {
                try
                {
                    logger.LogInformation("Character " + c.Name + " (" + c.Id + ") removed for good, deleted " + c.Deleted + ".");
                    gameData.PurgeDeletedCharacter(c);
                    inventoryProvider.Forget(c.Id);
                }
                catch (Exception exc)
                {
                    logger.LogError("Removing deleted character " + c.Id + " failed: " + exc);
                }
            }
            return expired.Count;
        }

        /// <summary>The lowest slot number none of the given characters has.</summary>
        internal static int FreeCharacterIndex(IReadOnlyList<Character> characters)
        {
            var index = 0;
            while (characters.Any(x => x.CharacterIndex == index)) index++;
            return index;
        }

        // the stream the character plays in lets it go (as an admin's remote kick does)
        private void TakeOutOfGame(Character c, string reason)
        {
            if (c.UserIdLock == null) return;
            var session = gameData.GetSessionByUserId(c.UserIdLock.Value, false);
            c.PrevUserIdLock = c.UserIdLock;
            c.UserIdLock = null;
            if (session == null) return;
            var gameEvent = gameData.CreateSessionEvent(GameEventType.PlayerRemove, session, new PlayerRemove
            {
                Reason = reason,
                UserId = c.UserId,
                CharacterId = c.Id
            });
            gameData.EnqueueGameEvent(gameEvent);
        }
    }
}
