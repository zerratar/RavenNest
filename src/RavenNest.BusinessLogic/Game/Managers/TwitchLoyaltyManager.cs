using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.DataModels;
using RavenNest.Twitch;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// Bits cheered and subs (bought or gifted) on Twitch, from the global bot (ROBotController), into the giver's
    /// loyalty with the streamer: the counts, the points and the loyalty exp (UserLoyalty.AddCheeredBits/AddGiftedSubs).
    /// </summary>
    /// <remarks>
    /// From v0.9.2.2a (January 2025) the game stopped sending these and the bot sent them here instead, but the
    /// endpoints only logged them, so nothing was counted until 2026-11-30. <see cref="BackfillFromBotLog"/> counts
    /// what the log kept (from 2025-07-12, when the server moved), once.
    /// </remarks>
    public class TwitchLoyaltyManager
    {
        // Twitch's login for gifts given anonymously
        public const string AnonymousGifter = "ananonymousgifter";
        private const string BackfillSetting = "loyalty-backfill-bot-log";
        public const string BotLogFile = "RavenNest.Controllers.ROBotController.log";
        // the bot may send an event twice (two connections to the channel, a retry after a lost answer)
        private static readonly TimeSpan RememberEventsFor = TimeSpan.FromHours(2);

        private readonly ILogger<TwitchLoyaltyManager> logger;
        private readonly GameData gameData;
        private readonly object mutex = new object();
        private readonly Dictionary<string, DateTime> seenEvents = new Dictionary<string, DateTime>();
        private readonly DateTime started = DateTime.UtcNow;
        private DateTime lastPrune = DateTime.UtcNow;

        public TwitchLoyaltyManager(ILogger<TwitchLoyaltyManager> logger, GameData gameData)
        {
            this.logger = logger;
            this.gameData = gameData;
        }

        /// <summary>Bits cheered in a channel; false when not counted (no Ravenfall account, seen before).</summary>
        public bool OnCheer(CheerBitsEvent evt)
        {
            if (evt == null || evt.Bits <= 0) return false;
            lock (mutex)
            {
                if (SeenBefore(evt.EventId)) return false;
                return Add(evt.Channel, FindGiver(evt.UserId, evt.UserName), evt.Bits, 0);
            }
        }

        /// <summary>A sub bought or gifted in a channel; false when not counted.</summary>
        public bool OnSubscription(UserSubscriptionEvent evt)
        {
            // "X is gifting 15 subs": each of the 15 comes as a gift of its own
            if (evt == null || evt.MassGiftCount > 0) return false;
            lock (mutex)
            {
                if (SeenBefore(evt.EventId)) return false;
                return Add(evt.Channel, FindGiver(evt.UserId, evt.UserName), 0, 1);
            }
        }

        private bool Add(string channel, User giver, int bits, int subs)
        {
            var streamer = gameData.GetUserByUsername(channel);
            return Add(streamer, giver, bits, subs);
        }

        private bool Add(User streamer, User giver, int bits, int subs)
        {
            if (streamer == null || giver == null || giver.Id == streamer.Id) return false;
            var loyalty = gameData.GetUserLoyalty(giver.Id, streamer.Id);
            if (loyalty == null)
            {
                loyalty = new UserLoyalty
                {
                    Id = Guid.NewGuid(),
                    Playtime = "00:00:00",
                    StreamerUserId = streamer.Id,
                    UserId = giver.Id,
                    Level = 1,
                };
                gameData.Add(loyalty);
            }
            if (bits > 0) loyalty.AddCheeredBits(bits);
            if (subs > 0) loyalty.AddGiftedSubs(subs);
            return true;
        }

        // the Twitch user id, or the login: bots before 2026-11-30 sent the chat message's id as the user id
        private User FindGiver(string twitchUserId, string login)
        {
            if (string.Equals(login, AnonymousGifter, StringComparison.OrdinalIgnoreCase)) return null;
            User user = null;
            if (!string.IsNullOrEmpty(twitchUserId) && twitchUserId.All(char.IsDigit))
                user = gameData.GetUserByTwitchId(twitchUserId);
            return user ?? gameData.GetUserByUsername(login);
        }

        private bool SeenBefore(string eventId)
        {
            if (string.IsNullOrEmpty(eventId)) return false;
            var now = DateTime.UtcNow;
            if (now - lastPrune > TimeSpan.FromMinutes(10))
            {
                foreach (var old in seenEvents.Where(x => now - x.Value > RememberEventsFor).Select(x => x.Key).ToList())
                    seenEvents.Remove(old);
                lastPrune = now;
            }
            if (seenEvents.ContainsKey(eventId)) return true;
            seenEvents[eventId] = now;
            return false;
        }

        private static readonly Regex LogLine = new Regex(
            @"^\[(?<at>\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)Z\] <Message> (?:(?<bits>\d+) bits cheered by (?<cheerer>\S+) to (?<cheerChannel>\S+?)" +
            @"|(?<gifter>\S+) gifted a sub to (?<receiver>\S+) on (?<giftChannel>\S+?)" +
            @"|(?<subscriber>\S+) subscribed to (?<subChannel>\S+?), total months subscribed (?<months>\d+))\.\s*$",
            RegexOptions.Compiled);

        private sealed class LoggedEvent
        {
            public DateTime At;
            public string Giver;
            public string Channel;
            public int Bits;
            public bool Gift;
            public int Months;
        }

        /// <summary>
        /// Once: counts the cheers and subs the bot log kept from before the endpoints counted them. Duplicate lines
        /// (the same event at the same second) count once, and "subscribed, 1 month" next to the same person's gifts
        /// in the channel is the announcement of a gift batch, not a sub. Does nothing once done.
        /// </summary>
        public void BackfillFromBotLog()
        {
            try
            {
                var settings = gameData.GetServerSettings(BackfillSetting);
                if (settings != null && !string.IsNullOrEmpty(settings.Value)) return;

                var path = Path.Combine(FolderPaths.LogsPath, BotLogFile);
                if (!File.Exists(path)) return;

                string[] lines;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream))
                    lines = reader.ReadToEnd().Split('\n');

                var events = new List<LoggedEvent>();
                var distinct = new HashSet<string>();
                var duplicates = 0;
                foreach (var raw in lines)
                {
                    var line = raw.TrimEnd('\r');
                    var m = LogLine.Match(line);
                    if (!m.Success) continue;
                    var at = DateTime.SpecifyKind(DateTime.ParseExact(m.Groups["at"].Value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), DateTimeKind.Utc);
                    // this server counts what comes in from now on itself
                    if (at >= started) continue;
                    if (!distinct.Add(line)) { duplicates++; continue; }
                    if (m.Groups["bits"].Success)
                        events.Add(new LoggedEvent { At = at, Giver = m.Groups["cheerer"].Value, Channel = m.Groups["cheerChannel"].Value, Bits = int.Parse(m.Groups["bits"].Value) });
                    else if (m.Groups["gifter"].Success)
                        events.Add(new LoggedEvent { At = at, Giver = m.Groups["gifter"].Value, Channel = m.Groups["giftChannel"].Value, Gift = true });
                    else
                        events.Add(new LoggedEvent { At = at, Giver = m.Groups["subscriber"].Value, Channel = m.Groups["subChannel"].Value, Months = int.Parse(m.Groups["months"].Value) });
                }

                // giver and channel -> when they gifted, to tell a gift batch's announcement from a sub
                var gifts = events.Where(e => e.Gift)
                    .GroupBy(e => (e.Giver.ToLowerInvariant(), e.Channel.ToLowerInvariant()))
                    .ToDictionary(g => g.Key, g => g.Select(e => e.At).ToList());

                var users = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
                foreach (var u in gameData.GetUsers())
                    if (u != null && !string.IsNullOrEmpty(u.UserName)) users.TryAdd(u.UserName, u);
                var looked = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
                User Find(string name)
                {
                    if (string.Equals(name, AnonymousGifter, StringComparison.OrdinalIgnoreCase)) return null;
                    if (users.TryGetValue(name, out var u)) return u;
                    if (!looked.TryGetValue(name, out u)) looked[name] = u = gameData.GetUserByUsername(name);
                    return u;
                }

                int cheers = 0, bits = 0, subs = 0, giftedSubs = 0, announcements = 0, notCounted = 0;
                var givers = new HashSet<Guid>();
                lock (mutex)
                {
                    foreach (var e in events)
                    {
                        if (!e.Gift && e.Bits == 0 && e.Months <= 1
                            && gifts.TryGetValue((e.Giver.ToLowerInvariant(), e.Channel.ToLowerInvariant()), out var times)
                            && times.Any(t => Math.Abs((t - e.At).TotalSeconds) <= 60))
                        {
                            announcements++;
                            continue;
                        }

                        var giver = Find(e.Giver);
                        if (!Add(Find(e.Channel), giver, e.Bits, e.Bits > 0 ? 0 : 1))
                        {
                            notCounted++;
                            continue;
                        }

                        givers.Add(giver.Id);
                        if (e.Bits > 0) { cheers++; bits += e.Bits; }
                        else if (e.Gift) giftedSubs++;
                        else subs++;
                    }
                }

                var summary = DateTime.UtcNow.ToString("yyyy-MM-dd") + ": " + cheers + " cheers (" + bits + " bits), " + giftedSubs + " gifted subs, "
                    + subs + " subs for " + givers.Count + " givers; " + notCounted + " without an account, "
                    + announcements + " gift announcements and " + duplicates + " duplicate lines skipped";
                settings ??= gameData.GetOrCreateServerSettings(BackfillSetting);
                settings.Value = summary;
                logger.LogWarning("Loyalty back-filled from the bot log " + summary + ".");
            }
            catch (Exception exc)
            {
                logger.LogError("Could not back-fill loyalty from the bot log: " + exc);
            }
        }
    }
}
