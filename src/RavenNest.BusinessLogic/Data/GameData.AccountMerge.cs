using System;
using System.Collections.Generic;
using System.Linq;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Data
{
    /// <summary>Lookups the account merge needs that GameData did not have.</summary>
    public partial class GameData
    {
        /// <summary>Every character of an account, deleted ones within their hold too.</summary>
        public IReadOnlyList<Character> GetAllCharactersOfUser(Guid userId) =>
            characters[nameof(User), userId] ?? (IReadOnlyList<Character>)Array.Empty<Character>();

        /// <summary>Empty when the achievements are not loaded (they are not, on today's server).</summary>
        public IReadOnlyList<UserAchievement> GetUserAchievements(Guid userId) =>
            userAchievements?.Entities.Where(x => x.UserId == userId).ToList() ?? new List<UserAchievement>();

        public IReadOnlyList<UserClaimedLoyaltyReward> GetClaimedLoyaltyRewards(Guid userId) =>
            claimedLoyaltyRewards[nameof(User), userId];

        public bool HasActiveSession(Guid userId) => GetActiveSessions().Any(x => x.UserId == userId);
    }
}
