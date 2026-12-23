using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     The thank-you boards (the owner, 2026-12-03: "I do want to give back to all my patreons"): the campaign's
    ///     member list, synced once a day (PatreonSupporterWatcher), credits everyone who supports or has supported
    ///     Ravenfall on the website's credits page, the tavern's board and the Founders' Wall in Home. Only the Ravenfall
    ///     account's Twitch name is ever shown, never the Patreon name or any amount; patrons who opt out on the website
    ///     and rows with no Ravenfall account are left off. Patrons are matched to an account by their linked Patreon,
    ///     else by the Twitch account they connected on Patreon, else by the email (2026-12-23: people pledge and never
    ///     link), else by an admin by hand. The email is only compared, never stored or shown.
    ///     The same list gives patrons their tier in Ravenfall (2026-12-16): whoever moves up on Patreon moves up here
    ///     with the next sync, linked again or not. The webhook did that and had stopped working without a word.
    /// </summary>
    public partial class PatreonManager
    {
        private static readonly TimeSpan ThanksCacheTime = TimeSpan.FromMinutes(10);
        private IReadOnlyList<PatreonThanks> thanks;
        private DateTime thanksMade;

        /// <summary>Set to test the sync locally with a saved member list (Development only): the file's path.</summary>
        public const string MembersFileVariable = "RAVENNEST_PATREON_MEMBERS_FILE";

        private static bool IsDevelopment =>
            string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        ///     Reads the campaign's members and updates the supporters. <paramref name="mayRefreshToken"/> is false
        ///     anywhere but production: the creator token is stored in the database, and a local server running on a copy
        ///     of it must never refresh it (that could end production's Patreon connection), so an expired one only skips
        ///     the sync. Returns what it did, for the log and the admin page.
        /// </summary>
        public async Task<string> SyncSupportersAsync(bool mayRefreshToken)
        {
            var pages = new List<JObject>();
            var file = Environment.GetEnvironmentVariable(MembersFileVariable);
            if (IsDevelopment && !string.IsNullOrEmpty(file))
            {
                if (!File.Exists(file)) return "no member file " + file;
                pages.Add(JObject.Parse(await File.ReadAllTextAsync(file)));
            }
            else
            {
                if (patreon == null || string.IsNullOrEmpty(patreon.CreatorAccessToken)) return "no creator token";
                if (string.IsNullOrEmpty(patreon.TokenType)) patreon.TokenType = "Bearer";
                var expires = patreon.LastUpdate;
                if (!string.IsNullOrEmpty(patreon.ExpiresIn) && int.TryParse(patreon.ExpiresIn, out var secs)) expires = expires.AddSeconds(secs);
                else expires = expires.AddDays(30);
                if (DateTime.UtcNow >= expires)
                {
                    if (!mayRefreshToken) return "the creator token has expired; only production refreshes it";
                    if (!await RefreshCreatorAccessTokenAsync()) return "the creator token could not be refreshed";
                }
                if (activeCampaign == null) await EnsureCampaignDetailsAsync();
                if (activeCampaign == null) return "no campaign";

                string MembersUrl(bool email) => "https://www.patreon.com/api/oauth2/v2/campaigns/" + activeCampaign.Id + "/members" +
                    "?include=currently_entitled_tiers,user" +
                    "&fields" + WebUtility.UrlEncode("[member]") + "=full_name,lifetime_support_cents,patron_status,pledge_relationship_start" + (email ? ",email" : "") +
                    "&fields" + WebUtility.UrlEncode("[tier]") + "=title,amount_cents" +
                    "&fields" + WebUtility.UrlEncode("[user]") + "=social_connections" +
                    "&page" + WebUtility.UrlEncode("[count]") + "=500";
                var withEmail = true;
                var url = MembersUrl(withEmail);
                var guard = 0;
                while (!string.IsNullOrEmpty(url) && guard++ < 100)
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, url);
                    request.Headers.TryAddWithoutValidation("Authorization", patreon.TokenType + " " + patreon.CreatorAccessToken);
                    using var response = await httpClient.SendAsync(request);
                    if (!response.IsSuccessStatusCode)
                    {
                        // the emails need a permission of their own: without it the rest of the list still has to come
                        if (withEmail && pages.Count == 0 && (int)response.StatusCode is 400 or 401 or 403)
                        {
                            withEmail = false;
                            url = MembersUrl(withEmail);
                            logger.LogWarning("Patreon answered " + (int)response.StatusCode + " to the member list with emails, asking without them.");
                            continue;
                        }
                        return "Patreon answered " + (int)response.StatusCode;
                    }
                    var page = JObject.Parse(await response.Content.ReadAsStringAsync());
                    pages.Add(page);
                    url = (string)page.SelectToken("links.next");
                }
            }
            return ApplySupporters(pages);
        }

        private static int TierOf(string title)
        {
            if (string.IsNullOrEmpty(title)) return 0;
            var best = 0;
            foreach (DataModels.Patreon t in Enum.GetValues(typeof(DataModels.Patreon)))
                if (t != DataModels.Patreon.None && title.IndexOf(t.ToString(), StringComparison.OrdinalIgnoreCase) >= 0 && (int)t > best) best = (int)t;
            return best;
        }

        /// <summary>
        ///     The accounts by email, for patrons who never linked Patreon. An account's email comes from its Twitch or
        ///     Kick login. One that several accounts share is left out: it does not say which of them pledged.
        /// </summary>
        private Dictionary<string, Guid> AccountsByEmail()
        {
            var found = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            var shared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var u in gameData.GetUsers())
            {
                var email = u.Email?.Trim();
                if (string.IsNullOrEmpty(email) || !email.Contains('@')) continue;
                if (!found.TryAdd(email, u.Id)) shared.Add(email);
            }
            foreach (var email in shared) found.Remove(email);
            return found;
        }

        private string ApplySupporters(List<JObject> pages)
        {
            Dictionary<string, Guid> byEmail = null;
            var now = DateTime.UtcNow;
            var tiers = new Dictionary<string, (int Level, string Title, long Cents)>();
            var twitch = new Dictionary<string, string>();
            foreach (var inc in pages.SelectMany(p => p["included"] as JArray ?? new JArray()).OfType<JObject>())
            {
                var id = (string)inc["id"];
                var type = (string)inc["type"];
                if (id == null) continue;
                if (type == "tier")
                {
                    var title = (string)inc.SelectToken("attributes.title");
                    var cents = inc.SelectToken("attributes.amount_cents");
                    tiers[id] = (TierOf(title), title, cents?.Type == JTokenType.Integer ? (long)cents : 0L);
                }
                else if (type == "user")
                {
                    var t = inc.SelectToken("attributes.social_connections.twitch.user_id");
                    if (t != null && t.Type != JTokenType.Null) twitch[id] = t.ToString();
                }
            }

            var rows = gameData.GetPatreonSupporters().Where(x => !string.IsNullOrEmpty(x.MemberId)).ToDictionary(x => x.MemberId);
            var seen = new HashSet<string>();
            int members = 0, matched = 0, added = 0, raised = 0, above = 0, former = 0;
            foreach (var m in pages.SelectMany(p => p["data"] as JArray ?? new JArray()).OfType<JObject>())
            {
                var memberId = (string)m["id"];
                if (string.IsNullOrEmpty(memberId) || !seen.Add(memberId)) continue;
                var status = (string)m.SelectToken("attributes.patron_status");
                var lifetime = m.SelectToken("attributes.lifetime_support_cents")?.Type == JTokenType.Integer ? (long)m.SelectToken("attributes.lifetime_support_cents") : 0L;
                // followers who never pledged are not supporters
                if (lifetime <= 0 && status != "active_patron") continue;
                members++;
                var entitled = (Level: 0, Title: (string)null, Cents: 0L);
                foreach (var t in m.SelectToken("relationships.currently_entitled_tiers.data") as JArray ?? new JArray())
                    if (tiers.TryGetValue((string)t["id"] ?? "", out var lv) && lv.Level > entitled.Level) entitled = lv;
                var tier = entitled.Level;
                var patreonUser = (string)m.SelectToken("relationships.user.data.id");
                long? patreonUserId = long.TryParse(patreonUser, out var pid) ? pid : (long?)null;
                twitch.TryGetValue(patreonUser ?? "", out var twitchId);
                DateTime? since = null;
                var start = m.SelectToken("attributes.pledge_relationship_start");
                if (start != null && start.Type == JTokenType.Date) since = ((DateTime)start).ToUniversalTime();
                else if (start != null && DateTime.TryParse(start.ToString(), out var parsed)) since = parsed.ToUniversalTime();

                if (!rows.TryGetValue(memberId, out var row))
                {
                    row = new PatreonSupporter { Id = Guid.NewGuid(), MemberId = memberId };
                    gameData.Add(row);
                    rows[memberId] = row;
                    added++;
                }
                row.PatreonUserId = patreonUserId ?? row.PatreonUserId;
                row.TwitchUserId = twitchId ?? row.TwitchUserId;
                row.PatreonName = (string)m.SelectToken("attributes.full_name");
                row.LifetimeCents = Math.Max(row.LifetimeCents, lifetime);
                if (since != null && (row.Since == null || since < row.Since)) row.Since = since;
                row.Active = status == "active_patron";
                // the sync runs often: a row nothing changed on is not worth a write each time
                if (now - row.LastSync > TimeSpan.FromHours(12)) row.LastSync = now;

                if (!row.UserSetByAdmin)
                {
                    Guid? user = null;
                    if (row.PatreonUserId != null) user = gameData.GetPatreonUser(row.PatreonUserId.Value)?.UserId;
                    if (user == null && !string.IsNullOrEmpty(row.TwitchUserId)) user = gameData.GetUserByTwitchId(row.TwitchUserId)?.Id;
                    // only for a row on no account yet: a weaker match never moves one
                    if (user == null && row.UserId == null)
                    {
                        var email = ((string)m.SelectToken("attributes.email"))?.Trim();
                        if (!string.IsNullOrEmpty(email) && (byEmail ??= AccountsByEmail()).TryGetValue(email, out var owner))
                        {
                            user = owner;
                            logger.LogInformation("Patreon: found the account of a patron who never linked, by email: " + gameData.GetUser(owner)?.UserName + ".");
                        }
                    }
                    if (user != null) row.UserId = user;
                }
                if (row.UserId != null)
                {
                    var has = gameData.GetUser(row.UserId.Value)?.PatreonTier ?? 0;
                    if (status == "active_patron")
                    {
                        if (RaiseTier(row, entitled.Level, entitled.Title, entitled.Cents)) raised++;
                        else if (has > tier) above++;
                    }
                    else if (has > 0) former++;
                }
                // the tier: the highest seen, from Patreon or the linked account
                var known = tier;
                if (row.UserId != null)
                {
                    var linked = gameData.GetPatreonUser(row.UserId.Value)?.Tier ?? 0;
                    var account = gameData.GetUser(row.UserId.Value)?.PatreonTier ?? 0;
                    known = Math.Max(known, Math.Max(linked, account));
                }
                // the creator's own account has a tier above the top one: clamp it to the tiers there are
                row.Tier = Math.Min((int)DataModels.Patreon.Phantom, Math.Max(row.Tier, known));
                if (row.UserId != null) matched++;
            }
            // whoever is not in the list any more is no patron now
            foreach (var row in rows.Values)
                if (!seen.Contains(row.MemberId)) row.Active = false;

            RemoveTiersOfLongGone();

            thanks = null;
            return "members " + members + ", on an account " + matched + ", new " + added + ", tiers raised " + raised
                + " (left alone: " + above + " above their pledge, " + former + " no longer patrons)";
        }

        /// <summary>
        ///     Gives a patron's account the tier Patreon says they have. Only ever up: a tier can have been given by hand,
        ///     and somebody else has to decide to take one away.
        /// </summary>
        private bool RaiseTier(PatreonSupporter row, int tier, string title, long cents)
        {
            if (tier <= 0) return false;
            var user = gameData.GetUser(row.UserId.Value);
            if (user == null) return false;
            var link = gameData.GetPatreonUser(user.Id);
            if (link != null && (link.Tier ?? 0) < tier)
            {
                link.Tier = tier;
                link.PledgeTitle = title;
                link.PledgeAmount = cents;
                link.Updated = DateTime.UtcNow;
            }
            var had = user.PatreonTier ?? 0;
            if (had >= tier) return false;
            user.PatreonTier = tier;
            logger.LogInformation("Patreon: " + user.UserName + " went from tier " + had + " to " + tier + " (" + title + ").");
            return true;
        }

        /// <summary>
        ///     Once (a server setting marks it), the owner's decision of 2026-12-16: former patrons who had neither played
        ///     nor streamed for over a year lose the tier left on their account. Right after a sync, so whoever pledges
        ///     again is safe, and pledging later brings the tier back. An account with no Patreon record is left alone (its
        ///     tier was given by hand), and so is a tier above the top one. The boards still thank them all.
        /// </summary>
        private void RemoveTiersOfLongGone()
        {
            const string marker = "patreon:tiers-of-long-gone:2026-12-16";
            const int most = 79; // as many as the owner saw on the list: more means something is wrong
            var setting = gameData.GetOrCreateServerSettings(marker);
            if (setting.Value == "done") return;
            var cutoff = new DateTime(2025, 12, 16, 0, 0, 0, DateTimeKind.Utc);

            DateTime? LastSeen(Guid userId)
            {
                DateTime? last = null;
                void Saw(DateTime? t) { if (t != null && (last == null || t > last)) last = t; }
                foreach (var c in gameData.GetCharactersByUserId(userId)) Saw(c.LastUsed);
                foreach (var s in gameData.GetSessionsByUserId(userId)) { Saw(s.Started); Saw(s.Updated); }
                return last;
            }

            var gone = gameData.GetPatreonSupporters()
                .Where(x => x.UserId != null && !string.IsNullOrEmpty(x.MemberId))
                .GroupBy(x => x.UserId.Value)
                .Where(g => g.All(x => !x.Active))
                .Select(g => gameData.GetUser(g.Key))
                .Where(u => u != null && u.PatreonTier > 0 && u.PatreonTier <= (int)DataModels.Patreon.Phantom && LastSeen(u.Id) < cutoff)
                .ToList();
            if (gone.Count > most)
            {
                logger.LogError("Patreon: " + gone.Count + " former patrons are long gone, more than the " + most + " agreed on. No tier was removed.");
                return;
            }
            foreach (var user in gone)
            {
                logger.LogInformation("Patreon: " + user.UserName + " is no longer a patron and long gone, tier " + user.PatreonTier + " removed.");
                user.PatreonTier = null;
                var link = gameData.GetPatreonUser(user.Id);
                if (link == null) continue;
                link.Tier = null;
                link.PledgeTitle = null;
                link.PledgeAmount = null;
            }
            setting.Value = "done";
            logger.LogWarning("Patreon: removed the tier of " + gone.Count + " former patrons who are long gone.");
        }

        /// <summary>
        ///     Everyone the boards thank, the highest tier first, then the most support within it (never shown). The
        ///     current patrons with a linked account are on it before the first sync too. Made at most every 10 minutes.
        /// </summary>
        /// <summary>
        ///     Accounts that are never thanked, whatever Patreon says: RavenfallOfficial is the global chat bot, not a
        ///     patron (the owner, 2026-12-03).
        /// </summary>
        private static readonly HashSet<string> NeverThanked = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ravenfallofficial" };

        public IReadOnlyList<PatreonThanks> Thanks()
        {
            var now = DateTime.UtcNow;
            var list = thanks;
            if (list != null && now - thanksMade < ThanksCacheTime) return list;

            var rows = gameData.GetPatreonSupporters();
            var hiddenUsers = new HashSet<Guid>(rows.Where(r => r.Hidden && r.UserId != null).Select(r => r.UserId.Value));
            var byUser = new Dictionary<Guid, (PatreonThanks Entry, long Cents)>();
            void Put(Guid userId, int tier, DateTime? since, bool active, long cents)
            {
                if (hiddenUsers.Contains(userId)) return;
                var user = gameData.GetUser(userId);
                if (user == null || (user.UserName != null && NeverThanked.Contains(user.UserName))) return;
                var name = !string.IsNullOrWhiteSpace(user.DisplayName) ? user.DisplayName : user.UserName;
                if (string.IsNullOrWhiteSpace(name)) return;
                var year = since?.Year ?? 0;
                if (byUser.TryGetValue(userId, out var had))
                {
                    var e = had.Entry;
                    e.Tier = Math.Max(e.Tier, tier);
                    e.Active |= active;
                    if (year > 0 && (e.Since == 0 || year < e.Since)) e.Since = year;
                    byUser[userId] = (e, had.Cents + cents);
                    return;
                }
                byUser[userId] = (new PatreonThanks { UserId = userId, Name = name, Tier = tier, Since = year, Active = active }, cents);
            }
            foreach (var r in rows) if (r.UserId != null && !r.Hidden) Put(r.UserId.Value, r.Tier, r.Since, r.Active, r.LifetimeCents);
            // before the first sync: the accounts with a tier now (after it, Patreon's list is the truth, as a tier
            // left on an account can be an old one); never the creator's own account, which has a tier above the top
            if (!rows.Any(r => !string.IsNullOrEmpty(r.MemberId)))
            foreach (var u in gameData.GetUsers())
            {
                var tier = u.PatreonTier ?? 0;
                if (tier <= 0 || tier > (int)DataModels.Patreon.Phantom || byUser.ContainsKey(u.Id)) continue;
                Put(u.Id, tier, gameData.GetPatreonUser(u.Id)?.Created, true, 0);
            }
            foreach (var e in byUser.Values)
                e.Entry.TierName = e.Entry.Tier > 0 ? ((DataModels.Patreon)Math.Min(e.Entry.Tier, (int)DataModels.Patreon.Phantom)).ToString() : "";
            list = byUser.Values
                .OrderByDescending(x => x.Entry.Tier).ThenByDescending(x => x.Cents).ThenBy(x => x.Entry.Since == 0 ? int.MaxValue : x.Entry.Since).ThenBy(x => x.Entry.Name)
                .Select(x => x.Entry).ToList();
            thanks = list;
            thanksMade = now;
            return list;
        }

        /// <summary>Is this account kept off the boards (its own choice on the website).</summary>
        public bool IsHiddenFromThanks(Guid userId) =>
            gameData.GetPatreonSupporters().Any(r => r.UserId == userId && r.Hidden);

        /// <summary>The website's switch: keep this account off the thank-you boards, or put it back.</summary>
        public void SetHiddenFromThanks(Guid userId, bool hidden)
        {
            var rows = gameData.GetPatreonSupporters().Where(r => r.UserId == userId).ToList();
            if (rows.Count == 0 && hidden)
            {
                // a patron the sync has not seen yet: a row of its own keeps the choice
                var row = new PatreonSupporter { Id = Guid.NewGuid(), UserId = userId, UserSetByAdmin = true, Hidden = true, LastSync = DateTime.UtcNow };
                gameData.Add(row);
            }
            foreach (var r in rows) r.Hidden = hidden;
            thanks = null;
        }

        /// <summary>Admin: attach a supporter row to a Ravenfall account (null takes it off again), or hide it.</summary>
        public bool SetSupporterAccount(Guid supporterId, Guid? userId)
        {
            var row = gameData.GetPatreonSupporter(supporterId);
            if (row == null) return false;
            row.UserId = userId;
            row.UserSetByAdmin = userId != null;
            thanks = null;
            // gives the account its tier now, not at the next round
            if (userId != null) PatreonSupporterWatcher.AskForSync();
            return true;
        }

        public bool SetSupporterHidden(Guid supporterId, bool hidden)
        {
            var row = gameData.GetPatreonSupporter(supporterId);
            if (row == null) return false;
            row.Hidden = hidden;
            thanks = null;
            return true;
        }

        /// <summary>The time and result of the last sync, for the admin page.</summary>
        public string LastSyncResult { get; set; }
        public DateTime? LastSyncTime { get; set; }
    }
}
