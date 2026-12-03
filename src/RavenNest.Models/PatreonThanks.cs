using System;

namespace RavenNest.Models
{
    /// <summary>
    ///     One name on the thank-you boards (the website's credits, the tavern's board and the Founders' Wall, 2026-12-03):
    ///     someone who supports or has supported Ravenfall on Patreon, by their Ravenfall account's Twitch name. Never the
    ///     Patreon name and never an amount (the owner). The list comes ordered: the highest tier first, then the most
    ///     support within it.
    /// </summary>
    public class PatreonThanks
    {
        public Guid UserId { get; set; }
        /// <summary>The Ravenfall account's Twitch name.</summary>
        public string Name { get; set; }
        /// <summary>The highest tier seen: 1 Mithril, 2 Rune, 3 Dragon, 4 Abraxas, 5 Phantom, 0 none known.</summary>
        public int Tier { get; set; }
        /// <summary>The tier's name, empty when none is known.</summary>
        public string TierName { get; set; }
        /// <summary>The year the support began, 0 when not known.</summary>
        public int Since { get; set; }
        /// <summary>A patron now.</summary>
        public bool Active { get; set; }
    }
}
