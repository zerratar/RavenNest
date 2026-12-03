using RavenNest.DataAnnotations;
using System;

namespace RavenNest.DataModels
{
    /// <summary>
    ///     Someone who has supported Ravenfall on Patreon, now or before (the thank-you boards, 2026-12-03): kept from the
    ///     campaign's member list once a day so the website, the tavern and the Founders' Wall can credit them. Only the
    ///     Ravenfall account's Twitch name is ever shown (the owner: never Patreon names, never amounts). The amount is
    ///     kept only to order the boards, and the Patreon name only so an admin can tell who an unmatched row is.
    /// </summary>
    public partial class PatreonSupporter : Entity<PatreonSupporter>
    {
        /// <summary>The Patreon member id (one per patron of the campaign).</summary>
        [PersistentData] private string memberId;
        /// <summary>The Patreon user id, matched against UserPatreon.PatreonId.</summary>
        [PersistentData] private long? patreonUserId;
        /// <summary>The Twitch user id the patron connected on Patreon, matched against User.UserId.</summary>
        [PersistentData] private string twitchUserId;
        /// <summary>The Ravenfall account it belongs to: found by the link or the Twitch connection, or attached by an admin.</summary>
        [PersistentData] private Guid? userId;
        /// <summary>An admin attached the account by hand: the sync never changes it.</summary>
        [PersistentData] private bool userSetByAdmin;
        /// <summary>Admin only: who the row is when no account is found. Never shown anywhere public.</summary>
        [PersistentData] private string patreonName;
        /// <summary>Never shown: only orders the boards.</summary>
        [PersistentData] private long lifetimeCents;
        [PersistentData] private DateTime? since;
        /// <summary>The highest tier seen (RavenNest.DataModels.Patreon), 0 when none is known.</summary>
        [PersistentData] private int tier;
        [PersistentData] private bool active;
        /// <summary>The patron asked not to be shown, or an admin hid the row.</summary>
        [PersistentData] private bool hidden;
        [PersistentData] private DateTime lastSync;
    }
}
