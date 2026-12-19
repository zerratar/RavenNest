using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Game
{
    public enum CharacterSwapResult
    {
        Done,
        NotFound,
        NotYours,
        AlreadyActive,
        AlreadyStored,
        InStream,
        NoFreeSlot,
        Cooldown
    }

    /// <summary>
    ///     Active and stored characters. An account keeps every character it has (merging two accounts can bring more than
    ///     three), but only the active ones can join a stream: 3, more for patrons. Stored ones keep everything and are
    ///     swapped in on the website, with a cooldown so a slot is not a way round the limit.
    /// </summary>
    public partial class PlayerManager
    {
        /// <summary>Stored characters went live about this day; the cooldown is short in the first week.</summary>
        public static readonly DateTime StoredCharactersLaunch = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);

        public const string CharacterSwapProperty = "character_swap";

        public static TimeSpan SwapCooldown =>
            DateTime.UtcNow < StoredCharactersLaunch.AddDays(7) ? TimeSpan.FromMinutes(5) : TimeSpan.FromHours(1);

        /// <summary>Active slots by Patreon tier: 3, Mithril and Rune 4, Dragon and Abraxas 5, Phantom 6.</summary>
        public static int ActiveSlotsForTier(int tier) => tier switch
        {
            >= 5 => 6,
            >= 3 => 5,
            >= 1 => 4,
            _ => MaxCharacterCount
        };

        public int ActiveSlots(Guid userId)
        {
            var user = gameData.GetUser(userId);
            if (user == null) return MaxCharacterCount;
            var tier = Math.Max(user.PatreonTier ?? 0, gameData.GetPatreonUser(userId)?.Tier ?? 0);
            return ActiveSlotsForTier(tier);
        }

        public static int CountActive(IReadOnlyList<Character> characters) => characters?.Count(x => x.Stored == null) ?? 0;

        /// <summary>
        ///     Stores the characters over the account's active slots (a patron whose tier dropped), the least recently played
        ///     first. Never one that is in a stream, nor <paramref name="keep"/> (the one joining right now).
        /// </summary>
        public int EnforceActiveSlots(Guid userId, Guid? keep = null)
        {
            var chars = gameData.GetCharactersByUserId(userId);
            if (chars == null) return 0;
            var over = CountActive(chars) - ActiveSlots(userId);
            if (over <= 0) return 0;

            var stored = 0;
            foreach (var c in chars.Where(x => x.Stored == null && x.UserIdLock == null && x.Id != keep)
                                   .OrderBy(x => x.LastUsed ?? DateTime.MinValue))
            {
                if (stored >= over) break;
                c.Stored = DateTime.UtcNow;
                stored++;
                logger.LogInformation("Character " + c.Name + " (" + c.Id + ", slot " + c.CharacterIndex + ") stored: over the account's active slots.");
            }
            return stored;
        }

        public TimeSpan? SwapCooldownLeft(Guid userId)
        {
            var last = gameData.GetUserProperty(userId, CharacterSwapProperty);
            if (string.IsNullOrEmpty(last) || !DateTime.TryParse(last, null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)) return null;
            var left = at.ToUniversalTime() + SwapCooldown - DateTime.UtcNow;
            return left > TimeSpan.Zero ? left : null;
        }

        /// <summary>Stores an active character, which frees its slot. Not while it is in a stream.</summary>
        public CharacterSwapResult StoreCharacter(Guid userId, Guid characterId)
        {
            var c = gameData.GetCharacter(characterId);
            if (c == null) return CharacterSwapResult.NotFound;
            if (c.UserId != userId) return CharacterSwapResult.NotYours;
            if (c.Stored != null) return CharacterSwapResult.AlreadyStored;
            if (c.UserIdLock != null) return CharacterSwapResult.InStream;
            c.Stored = DateTime.UtcNow;
            logger.LogInformation("Character " + c.Name + " (" + c.Id + ", slot " + c.CharacterIndex + ") stored by its player.");
            return CharacterSwapResult.Done;
        }

        /// <summary>Makes a stored character active, if there is a free active slot and the swap cooldown is over.</summary>
        public CharacterSwapResult ActivateCharacter(Guid userId, Guid characterId)
        {
            var c = gameData.GetCharacter(characterId);
            if (c == null) return CharacterSwapResult.NotFound;
            if (c.UserId != userId) return CharacterSwapResult.NotYours;
            if (c.Stored == null) return CharacterSwapResult.AlreadyActive;
            if (CountActive(gameData.GetCharactersByUserId(userId)) >= ActiveSlots(userId)) return CharacterSwapResult.NoFreeSlot;
            if (SwapCooldownLeft(userId) != null) return CharacterSwapResult.Cooldown;
            c.Stored = null;
            gameData.SetUserProperty(userId, CharacterSwapProperty, DateTime.UtcNow.ToString("o"));
            logger.LogInformation("Character " + c.Name + " (" + c.Id + ", slot " + c.CharacterIndex + ") made active by its player.");
            return CharacterSwapResult.Done;
        }

        /// <summary>
        ///     The character a join picks: the one the identifier names, but a plain join (no alias or number) whose usual
        ///     character is stored takes the first active one instead. Null with <paramref name="stored"/> set when the
        ///     named character is stored.
        /// </summary>
        private Character PickJoinCharacter(Guid userId, string identifier, out Character stored)
        {
            stored = null;
            var c = gameData.GetCharacterByUserId(userId, identifier);
            if (c == null || c.Stored == null) return c;

            var plain = string.IsNullOrWhiteSpace(identifier) || identifier.Trim() == "0" || identifier.Trim() == "1";
            if (plain)
            {
                var first = (gameData.GetCharactersByUserId(userId) ?? Array.Empty<Character>())
                    .Where(x => x.Stored == null).OrderBy(x => x.CharacterIndex).FirstOrDefault();
                if (first != null) return first;
            }

            stored = c;
            return null;
        }
    }
}
