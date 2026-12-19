using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Game
{
    public enum AccountLinkResult
    {
        Linked,
        AlreadyLinked,
        /// <summary>The login has its own Ravenfall account; a merge is offered (it waits in the pending merges).</summary>
        OtherAccount,
        /// <summary>This account already has another login of the same platform.</summary>
        PlatformTaken,
        Invalid
    }

    public enum AccountUnlinkResult
    {
        Done,
        NotLinked,
        LastLogin
    }

    /// <summary>
    ///     A login proven through OAuth that belongs to another account. Held a short while for the merge step, so the
    ///     merge never has to trust anything the page sends back.
    /// </summary>
    public class PendingAccountMerge
    {
        public Guid UserId { get; set; }
        public Guid OtherUserId { get; set; }
        public string Platform { get; set; }
        public string PlatformName { get; set; }
        public DateTime Expires { get; set; }
    }

    /// <summary>
    ///     A Kick sign in that is not connected to any account, but whose email is on exactly one account. Held for the
    ///     browser that did it until that browser signs in to the account with Twitch or its password; only then is Kick
    ///     connected. The email alone never signs anyone in: Kick may not check emails the way Twitch does.
    /// </summary>
    public class HeldKickSignIn
    {
        public Guid UserId { get; set; }
        public string AccountName { get; set; }
        public string KickId { get; set; }
        public string KickName { get; set; }
        public string Picture { get; set; }
        public RavenNest.Kick.KickRequests.KickAuth Auth { get; set; }
        public DateTime Expires { get; set; }
    }

    /// <summary>
    ///     Linking logins (Twitch, Kick, Discord) to one Ravenfall account from the website.
    ///     <para>
    ///         Linking is started by a signed in player: <see cref="CreateTicket"/> gives a one-time value that rides
    ///         along in the OAuth state. When the platform sends them back, the ticket must still be there and belong to
    ///         the account signed in on that browser, so nobody can link a login into someone else's account. Never by
    ///         name: the same name on two platforms can be two people.
    ///     </para>
    /// </summary>
    public class AccountLinks
    {
        public static readonly TimeSpan TicketLife = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan MergeOfferLife = TimeSpan.FromMinutes(30);

        private readonly GameData gameData;
        private readonly ILogger<AccountLinks> logger;
        private readonly ConcurrentDictionary<string, (Guid UserId, string Platform, DateTime Expires)> tickets = new();
        private readonly ConcurrentDictionary<Guid, PendingAccountMerge> pendingMerges = new();
        private readonly ConcurrentDictionary<string, HeldKickSignIn> heldKickSignIns = new();

        /// <summary>
        ///     The one active account with this email, or null when none or more than one has it. Account emails come
        ///     from Twitch or Kick, never typed in on our side.
        /// </summary>
        public User FindAccountByEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            email = email.Trim();
            var found = gameData.GetUsers()
                .Where(u => (u.Status ?? 0) == 0 && !string.IsNullOrWhiteSpace(u.Email)
                    && string.Equals(u.Email.Trim(), email, StringComparison.OrdinalIgnoreCase))
                .Take(2).ToList();
            return found.Count == 1 ? found[0] : null;
        }

        public void HoldKickSignIn(string browserSession, HeldKickSignIn held)
        {
            if (string.IsNullOrEmpty(browserSession) || held == null) return;
            held.Expires = DateTime.UtcNow + TicketLife;
            heldKickSignIns[browserSession] = held;
        }

        public HeldKickSignIn PeekKickSignIn(string browserSession)
        {
            if (string.IsNullOrEmpty(browserSession) || !heldKickSignIns.TryGetValue(browserSession, out var h)) return null;
            if (h.Expires < DateTime.UtcNow) { heldKickSignIns.TryRemove(browserSession, out _); return null; }
            return h;
        }

        public HeldKickSignIn TakeKickSignIn(string browserSession)
        {
            var h = PeekKickSignIn(browserSession);
            if (h != null) heldKickSignIns.TryRemove(browserSession, out _);
            return h;
        }

        public AccountLinks(GameData gameData, ILogger<AccountLinks> logger)
        {
            this.gameData = gameData;
            this.logger = logger;
        }

        public static bool IsKnownPlatform(string platform) =>
            platform == "twitch" || platform == "kick" || platform == "discord";

        public string CreateTicket(Guid userId, string platform)
        {
            Sweep();
            var bytes = RandomNumberGenerator.GetBytes(24);
            var nonce = Convert.ToHexString(bytes).ToLowerInvariant();
            tickets[nonce] = (userId, platform?.ToLowerInvariant(), DateTime.UtcNow + TicketLife);
            return nonce;
        }

        /// <summary>Uses up a ticket. True only if it exists, has not run out, and was made for this account and platform.</summary>
        public bool TryUseTicket(string nonce, Guid signedInUserId, string platform)
        {
            if (string.IsNullOrEmpty(nonce) || !tickets.TryRemove(nonce, out var t)) return false;
            return t.UserId == signedInUserId
                && t.Expires > DateTime.UtcNow
                && string.Equals(t.Platform, platform, StringComparison.OrdinalIgnoreCase);
        }

        public AccountLinkResult Link(Guid userId, string platform, string platformId, string platformName,
            string accessToken, string refreshToken, string profilePicture = null)
        {
            platform = platform?.ToLowerInvariant();
            if (!IsKnownPlatform(platform) || string.IsNullOrWhiteSpace(platformId) || platformId.Trim() == "0") return AccountLinkResult.Invalid;
            var user = gameData.GetUser(userId);
            if (user == null) return AccountLinkResult.Invalid;

            var owner = gameData.GetUser(platformId, platform);
            if (owner != null && owner.Id == userId)
            {
                var row = gameData.GetUserAccess(userId, platform);
                if (row != null) StoreTokens(row, accessToken, refreshToken, profilePicture);
                return AccountLinkResult.AlreadyLinked;
            }

            var mine = gameData.GetUserAccess(userId, platform);
            if (mine != null) return AccountLinkResult.PlatformTaken;

            if (owner != null)
            {
                pendingMerges[userId] = new PendingAccountMerge
                {
                    UserId = userId,
                    OtherUserId = owner.Id,
                    Platform = platform,
                    PlatformName = platformName,
                    Expires = DateTime.UtcNow + MergeOfferLife
                };
                logger.LogInformation("Account link: " + platform + " login " + platformName + " (" + platformId + ") belongs to account "
                    + owner.UserName + " (" + owner.Id + "), merge offered to " + user.UserName + " (" + user.Id + ").");
                return AccountLinkResult.OtherAccount;
            }

            var access = new UserAccess
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Platform = platform,
                PlatformId = platformId.Trim().ToLowerInvariant(),
                PlatformUsername = platformName,
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow,
            };
            StoreTokens(access, accessToken, refreshToken, profilePicture);
            gameData.Add(access);
            logger.LogInformation("Account link: " + platform + " login " + platformName + " (" + platformId + ") linked to "
                + user.UserName + " (" + user.Id + ").");
            return AccountLinkResult.Linked;
        }

        /// <summary>Removes a login from the account. Never the last one; a merged account keeps its characters.</summary>
        public AccountUnlinkResult Unlink(Guid userId, string platform)
        {
            var rows = gameData.GetUserAccess(userId).ToList();
            var row = rows.FirstOrDefault(x => string.Equals(x.Platform, platform, StringComparison.OrdinalIgnoreCase));
            if (row == null) return AccountUnlinkResult.NotLinked;
            if (rows.Count <= 1) return AccountUnlinkResult.LastLogin;
            gameData.Remove(row);
            logger.LogInformation("Account link: " + row.Platform + " login " + row.PlatformUsername + " (" + row.PlatformId
                + ") removed from account " + userId + ".");
            return AccountUnlinkResult.Done;
        }

        public PendingAccountMerge GetPendingMerge(Guid userId)
        {
            if (!pendingMerges.TryGetValue(userId, out var m)) return null;
            if (m.Expires <= DateTime.UtcNow)
            {
                pendingMerges.TryRemove(userId, out _);
                return null;
            }
            return m;
        }

        public void ClearPendingMerge(Guid userId) => pendingMerges.TryRemove(userId, out _);

        private static void StoreTokens(UserAccess row, string accessToken, string refreshToken, string profilePicture)
        {
            if (!string.IsNullOrEmpty(accessToken)) row.AccessToken = accessToken;
            if (!string.IsNullOrEmpty(refreshToken)) row.RefreshToken = refreshToken;
            if (!string.IsNullOrEmpty(profilePicture)) row.ProfilePicture = profilePicture;
            row.Updated = DateTime.UtcNow;
        }

        private void Sweep()
        {
            var now = DateTime.UtcNow;
            foreach (var t in tickets)
                if (t.Value.Expires <= now) tickets.TryRemove(t.Key, out _);
            foreach (var m in pendingMerges)
                if (m.Value.Expires <= now) pendingMerges.TryRemove(m.Key, out _);
        }
    }
}
