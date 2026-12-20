using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using RavenNest.BusinessLogic;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game;
using RavenNest.BusinessLogic.Kick;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     The running games as stream cards for /streams and the front page. One card per game, with every platform it
    ///     is live on: Twitch and Kick are asked (at most once a minute) whether the account's channels are live, since
    ///     neither the game nor the server knows where a game is being streamed. When a platform does not answer, the
    ///     account's logins decide, like before: Twitch when it has a Twitch login, Kick when it only has Kick.
    /// </summary>
    public class TwitchService
    {
        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(1);

        private readonly GameData gameData;
        private readonly KickChat kick;
        private readonly AppSettings settings;
        private readonly ILogger<TwitchService> logger;

        private readonly ConcurrentDictionary<string, (TwitchLive Live, DateTime Fetched)> twitchLive = new();
        private readonly SemaphoreSlim tokenMutex = new(1, 1);
        private string appToken;
        private DateTime appTokenExpires;

        public TwitchService(GameData gameData, KickChat kick, IOptions<AppSettings> settings, ILogger<TwitchService> logger)
        {
            this.gameData = gameData;
            this.kick = kick;
            this.settings = settings.Value;
            this.logger = logger;
        }

        public async Task<IReadOnlyList<TwitchStream>> GetStreamsAsync()
        {
            var output = await BuildAsync(gameData.GetActiveSessions());
            var ran = new Random();
            return output.OrderBy(x => ran.Next()).ToList();
        }

        /// <summary>
        ///     The stream of this account's game, to link to the channel it is watched on (Kick for a Kick streamer, or
        ///     one whose Twitch channel is gone); null when it has no game running.
        /// </summary>
        public async Task<TwitchStream> GetStreamAsync(Guid userId)
        {
            var session = gameData.GetActiveSessions().FirstOrDefault(x => x.UserId == userId);
            if (session == null) return null;
            var output = await BuildAsync(new[] { session });
            return output.FirstOrDefault();
        }

        private async Task<List<TwitchStream>> BuildAsync(IEnumerable<RavenNest.DataModels.GameSession> sessions)
        {
            var rows = sessions.Select(s => (Session: s, User: gameData.GetUser(s.UserId))).Where(x => x.User != null)
                .Select(x => (x.Session, x.User, Twitch: gameData.GetUserAccess(x.User.Id, "twitch"), Kick: gameData.GetUserAccess(x.User.Id, "kick")))
                .ToList();

            var twitchTask = GetTwitchLiveAsync(rows.Where(x => x.Twitch != null).Select(x => x.Twitch.PlatformId));
            var kickTask = rows.Any(x => x.Kick != null)
                ? kick.GetChannelsAsync(rows.Where(x => x.Kick != null).Select(x => x.Kick.PlatformId))
                : Task.FromResult<IReadOnlyDictionary<string, KickChat.KickChannelInfo>>(new Dictionary<string, KickChat.KickChannelInfo>());
            // accounts on both: a Twitch channel that is gone (suspended, banned, deleted) sends people to Kick
            var goneTask = GetTwitchGoneAsync(rows.Where(x => x.Twitch != null && x.Kick != null).Select(x => x.Twitch.PlatformId));
            var twitch = await twitchTask;
            var kickChannels = await kickTask;
            var twitchGone = await goneTask;

            var output = new List<TwitchStream>();
            foreach (var (session, user, tw, kc) in rows)
            {
                var s = new TwitchStream
                {
                    UserId = user.Id,
                    Uptime = DateTime.UtcNow - session.Started,
                    PlayerCount = gameData.GetActiveSessionCharacters(session).Count,
                    LatestVersion = ClientVersionInfo.Latest(gameData),
                };
                (s.ClientVersion, s.IsLatestVersion) = ClientVersionInfo.Of(gameData, session);

                if (tw != null || kc == null)
                {
                    s.TwitchName = tw?.PlatformUsername ?? user.UserName;
                    if (tw != null && twitch.Known.Contains(tw.PlatformId))
                    {
                        twitch.Live.TryGetValue(tw.PlatformId, out var t);
                        s.TwitchLive = t != null;
                        if (t != null) { s.TwitchName = t.Login ?? s.TwitchName; s.TwitchTitle = t.Title; s.TwitchThumbnail = t.Thumbnail; s.TwitchStarted = t.StartedAt; }
                    }
                }
                if (kc != null)
                {
                    kickChannels.TryGetValue(kc.PlatformId ?? "", out var ch);
                    s.KickName = kc.PlatformUsername ?? user.UserName;
                    s.KickSlug = ch?.Slug ?? KickSlug(kc.PlatformUsername);
                    if (ch != null) { s.KickLive = ch.IsLive; s.KickTitle = ch.Title; s.KickThumbnail = ch.Thumbnail; s.KickStarted = ch.IsLive ? ch.StartedAt : null; }
                }
                s.Watching = s.OnTwitch || !s.OnKick ? "twitch" : "kick";
                if (s.TwitchName == null) s.Watching = "kick";
                else if (kc != null && !s.OnTwitch && twitchGone.Contains(tw?.PlatformId ?? ""))
                {
                    // the Twitch channel no longer exists: the stream is on Kick, live or not
                    s.TwitchName = null;
                    s.TwitchLive = null;
                    s.Watching = "kick";
                }
                output.Add(s);
            }
            return output;
        }

        private sealed class TwitchLive
        {
            public string Login { get; set; }
            public string Title { get; set; }
            public string Thumbnail { get; set; }
            public DateTime? StartedAt { get; set; }
        }

        /// <summary>Which of these Twitch user ids are live. Known holds the ids Twitch answered for (live or not).</summary>
        private readonly ConcurrentDictionary<string, (bool Exists, DateTime Fetched)> twitchUsers = new();

        /// <summary>The ids of these Twitch users that Twitch no longer has (suspended or deleted); asked every 6 hours.</summary>
        private async Task<HashSet<string>> GetTwitchGoneAsync(IEnumerable<string> userIds)
        {
            var gone = new HashSet<string>();
            var ids = userIds.Where(x => !string.IsNullOrEmpty(x) && x.All(char.IsDigit)).Distinct().ToList();
            var missing = new List<string>();
            foreach (var id in ids)
            {
                if (twitchUsers.TryGetValue(id, out var c) && DateTime.UtcNow - c.Fetched < TimeSpan.FromHours(6))
                {
                    if (!c.Exists) gone.Add(id);
                }
                else missing.Add(id);
            }
            if (missing.Count == 0) return gone;

            try
            {
                var token = await GetTwitchAppTokenAsync();
                if (token == null) return gone;
                foreach (var chunk in missing.Chunk(100))
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.twitch.tv/helix/users?" + string.Join("&", chunk.Select(x => "id=" + x)));
                    req.Headers.Add("Client-Id", settings.TwitchClientId);
                    req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    using var res = await http.SendAsync(req);
                    if (!res.IsSuccessStatusCode)
                    {
                        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) appToken = null;
                        logger.LogError("Twitch users: " + (int)res.StatusCode);
                        continue;
                    }
                    var found = ((JObject.Parse(await res.Content.ReadAsStringAsync())["data"] as JArray) ?? new JArray())
                        .Select(x => (string)x["id"]).Where(x => x != null).ToHashSet();
                    var now = DateTime.UtcNow;
                    foreach (var id in chunk)
                    {
                        var exists = found.Contains(id);
                        twitchUsers[id] = (exists, now);
                        if (!exists) gone.Add(id);
                    }
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Twitch users: " + exc.Message);
            }
            return gone;
        }

        private async Task<(HashSet<string> Known, Dictionary<string, TwitchLive> Live)> GetTwitchLiveAsync(IEnumerable<string> userIds)
        {
            var known = new HashSet<string>();
            var live = new Dictionary<string, TwitchLive>();
            var ids = userIds.Where(x => !string.IsNullOrEmpty(x) && x.All(char.IsDigit)).Distinct().ToList();
            var missing = new List<string>();
            foreach (var id in ids)
            {
                if (twitchLive.TryGetValue(id, out var c))
                {
                    known.Add(id);
                    if (c.Live != null) live[id] = c.Live;
                    if (DateTime.UtcNow - c.Fetched > Fresh) missing.Add(id);
                }
                else missing.Add(id);
            }
            if (missing.Count == 0) return (known, live);

            try
            {
                var token = await GetTwitchAppTokenAsync();
                if (token == null) return (known, live);
                foreach (var chunk in missing.Chunk(100))
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.twitch.tv/helix/streams?first=100&" + string.Join("&", chunk.Select(x => "user_id=" + x)));
                    req.Headers.Add("Client-Id", settings.TwitchClientId);
                    req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    using var res = await http.SendAsync(req);
                    if (!res.IsSuccessStatusCode)
                    {
                        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) appToken = null;
                        logger.LogError("Twitch streams: " + (int)res.StatusCode);
                        continue;
                    }
                    var data = JObject.Parse(await res.Content.ReadAsStringAsync())["data"] as JArray;
                    var now = DateTime.UtcNow;
                    foreach (var id in chunk)
                    {
                        twitchLive[id] = (null, now);
                        known.Add(id);
                        live.Remove(id);
                    }
                    foreach (var x in data ?? new JArray())
                    {
                        var id = (string)x["user_id"];
                        if (string.IsNullOrEmpty(id) || (string)x["type"] != "live") continue;
                        var t = new TwitchLive
                        {
                            Login = (string)x["user_login"],
                            Title = (string)x["title"],
                            Thumbnail = ((string)x["thumbnail_url"])?.Replace("{width}", "320").Replace("{height}", "180"),
                            StartedAt = x["started_at"]?.Type == JTokenType.Date ? ((DateTime)x["started_at"]).ToUniversalTime() : null,
                        };
                        twitchLive[id] = (t, now);
                        live[id] = t;
                    }
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Twitch streams: " + exc.Message);
            }
            return (known, live);
        }

        private async Task<string> GetTwitchAppTokenAsync()
        {
            if (appToken != null && DateTime.UtcNow < appTokenExpires) return appToken;
            await tokenMutex.WaitAsync();
            try
            {
                if (appToken != null && DateTime.UtcNow < appTokenExpires) return appToken;
                using var res = await http.PostAsync("https://id.twitch.tv/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = settings.TwitchClientId,
                    ["client_secret"] = settings.TwitchClientSecret,
                    ["grant_type"] = "client_credentials",
                }));
                if (!res.IsSuccessStatusCode)
                {
                    logger.LogError("Twitch streams: no app token: " + (int)res.StatusCode);
                    return null;
                }
                var j = JObject.Parse(await res.Content.ReadAsStringAsync());
                appToken = (string)j["access_token"];
                appTokenExpires = DateTime.UtcNow.AddSeconds(Math.Max(300, (int?)j["expires_in"] ?? 3600) - 120);
                return appToken;
            }
            finally
            {
                tokenMutex.Release();
            }
        }

        /// <summary>Kick's channel slug from the name when Kick did not answer: lower case, underscores as hyphens.</summary>
        private static string KickSlug(string name) => string.IsNullOrEmpty(name) ? null : name.Trim().ToLowerInvariant().Replace('_', '-');
    }

    /// <summary>One running game. Twitch* is set when the account has a Twitch login (or no Kick one), Kick* when it has Kick.</summary>
    public class TwitchStream
    {
        /// <summary>The account that runs the game.</summary>
        public Guid UserId { get; set; }
        public string TwitchName { get; set; }
        /// <summary>Null when Twitch was not asked or did not answer.</summary>
        public bool? TwitchLive { get; set; }
        public string TwitchTitle { get; set; }
        public string TwitchThumbnail { get; set; }

        public string KickName { get; set; }
        public string KickSlug { get; set; }
        public bool? KickLive { get; set; }
        public string KickTitle { get; set; }
        public string KickThumbnail { get; set; }

        /// <summary>The platform the card plays: "twitch" or "kick".</summary>
        public string Watching { get; set; } = "twitch";

        public DateTime? TwitchStarted { get; set; }
        public DateTime? KickStarted { get; set; }

        public int PlayerCount { get; set; }
        /// <summary>How long the game has run (some run for months without a stop).</summary>
        public TimeSpan Uptime { get; set; }

        /// <summary>How long the stream has been live, from the platform; null when it did not say.</summary>
        public TimeSpan? LiveFor
        {
            get
            {
                var starts = new[] { OnTwitch ? TwitchStarted : null, OnKick ? KickStarted : null }.Where(x => x != null).ToList();
                if (starts.Count == 0) return null;
                var t = DateTime.UtcNow - starts.Min().Value;
                return t < TimeSpan.Zero ? TimeSpan.Zero : t;
            }
        }
        public bool IsVisible { get; set; }
        public string ClientVersion { get; set; }
        public bool IsLatestVersion { get; set; }
        public string LatestVersion { get; set; }

        /// <summary>Live on Twitch, or not known and nothing says Kick instead.</summary>
        public bool OnTwitch => TwitchName != null && (TwitchLive == true || (TwitchLive == null && KickLive != true));
        /// <summary>Live on Kick, or not known and the account has no Twitch login.</summary>
        public bool OnKick => KickName != null && (KickLive == true || (KickLive == null && TwitchName == null));
        public bool OnBoth => OnTwitch && OnKick;
        /// <summary>Both platforms answered and neither is live: the game runs off stream.</summary>
        public bool NotLive => !OnTwitch && !OnKick;

        public bool IsKick => Watching == "kick";
        public string PlatformTitle => IsKick ? "Kick" : "Twitch";
        /// <summary>The name of the platform being watched (both names show on the card).</summary>
        public string TwitchUserName => IsKick ? KickName : TwitchName;
        public string UserTitle => (IsKick ? KickTitle : TwitchTitle) ?? "";
        public string TwitchUrl => "https://www.twitch.tv/" + TwitchName;
        public string KickUrl => "https://kick.com/" + KickSlug;
        public string ChannelUrl => IsKick ? KickUrl : TwitchUrl;
        public string PlayerUrl => IsKick
            ? "https://player.kick.com/" + KickSlug + "?autoplay=false"
            : "https://player.twitch.tv/?channel=" + TwitchName + "&autoplay=false&parent=www.ravenfall.stream&parent=ravenfall.stream&parent=www.ravenfall.gg&parent=ravenfall.gg&parent=localhost";
        /// <summary>Empty for a Kick stream without a thumbnail (the card shows its plain background).</summary>
        public string PreviewUrl => IsKick ? (KickThumbnail ?? "") : (TwitchThumbnail ?? "https://static-cdn.jtvnw.net/previews-ttv/live_user_" + TwitchName + "-320x180.jpg");
    }

    /// <summary>The game version a stream runs, for the stream cards and the towns list.</summary>
    public static class ClientVersionInfo
    {
        public static (string Version, bool IsLatest) Of(GameData gameData, DataModels.GameSession session)
        {
            var state = session != null ? gameData.GetSessionState(session.Id) : null;
            var version = state?.ClientVersion;
            if (string.IsNullOrWhiteSpace(version)) return (null, false);
            version = version.Trim();
            return (version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? version : "v" + version, gameData.IsExpectedVersion(version));
        }

        /// <summary>The newest release, for the badge's tooltip.</summary>
        public static string Latest(GameData gameData)
        {
            var version = gameData.Client?.ClientVersion;
            return string.IsNullOrWhiteSpace(version) ? null : (version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? version : "v" + version);
        }
    }
}
