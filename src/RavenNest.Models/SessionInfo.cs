using System;
using System.Collections.Generic;

namespace RavenNest.Models
{
    public class SessionInfo
    {
        public Guid Id { get; set; }
        public string SessionId { get; set; }
        [Obsolete("Use Connections instead.")]
        public string TwitchUserId { get; set; }
        public Guid UserId { get; set; }
        public string UserName { get; set; }
        public bool Authenticated { get; set; }
        public bool Moderator { get; set; }
        public bool Administrator { get; set; }
        public bool RequiresPasswordChange { get; set; }
        public bool CanChangeClanName { get; set; }
        public int Tier { get; set; }
        public List<CharacterGameSession> PlaySessions { get; set; }
        public List<AuthServiceConnection> Connections { get; set; }
        public Guid? ActiveCharacterId { get; set; }
        public bool UserNameChanged { get; set; }
        /// <summary>A Kick sign in whose login is not connected to any account (nothing was signed in).</summary>
        public bool KickNotLinked { get; set; }
        /// <summary>With <see cref="KickNotLinked"/>: the one account that has the Kick login's email. Signing in to it connects Kick.</summary>
        public string KickEmailAccount { get; set; }
        public bool KickEmailAccountHasTwitch { get; set; }
        public bool KickEmailAccountHasPassword { get; set; }
        /// <summary>Set on the sign in that just connected a held Kick login (the Kick name).</summary>
        public string KickConnected { get; set; }
        public AuthToken AuthToken { get; set; }
        public bool Extension { get; set; }
        public PatreonInfo Patreon { get; set; }
    }

    public class PatreonInfo
    {
        public Guid? UserId { get; set; }
        public string TwitchUserId { get; set; }
        public string PledgeTitle { get; set; }
        public string FirstName { get; set; }
        public string FullName { get; set; }
        public long? PatreonId { get; set; }
        public long? PledgeAmount { get; set; }
        public string Email { get; set; }
        public int? Tier { get; set; }
        public string ProfilePicture { get; set; }
        public DateTime? Updated { get; set; }
        public DateTime? Created { get; set; }
    }
}
