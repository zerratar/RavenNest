using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RavenNest.BusinessLogic.Data;

namespace RavenNest.BusinessLogic.Kick
{
    /// <summary>
    ///     Kick chat for the hosted bot. Kick has no chat connection a bot can open (only webhooks), so Kick posts every chat
    ///     message of a subscribed channel to us (<c>/api/kick</c>), we check Kick's signature and hand the message
    ///     to ROBot, which runs the command and answers in Kick chat itself with the streamer's token. We keep that token
    ///     fresh and pass it along with each message. See docs/kick-and-linked-accounts-design.md (game repo), section 5.
    /// </summary>
    public class KickChat
    {
        public const string ChatEnabledProperty = "kick_chat";
        public const string ChatScope = "chat:write";
        private const string ApiUrl = "https://api.kick.com/";
        private const string IdUrl = "https://id.kick.com/";

        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        private readonly GameData gameData;
        private readonly IRavenBotApiClient ravenbot;
        private readonly ILogger<KickChat> logger;
        private readonly AppSettings settings;

        private readonly SemaphoreSlim tokenMutex = new SemaphoreSlim(1);
        private string appToken;
        private DateTime appTokenExpires;

        private RSA publicKey;
        private DateTime publicKeyFetched;

        // Kick may send a message twice; its message id header is the key to drop repeats
        private readonly ConcurrentDictionary<string, DateTime> seen = new();
        // a channel whose subscription was checked lately is not checked again on every game start
        private readonly ConcurrentDictionary<string, DateTime> subscribedChecked = new();
        private DateTime lastSweep = DateTime.UtcNow;

        public KickChat(GameData gameData, IRavenBotApiClient ravenbot, ILogger<KickChat> logger, IOptions<AppSettings> settings)
        {
            this.gameData = gameData;
            this.ravenbot = ravenbot;
            this.logger = logger;
            this.settings = settings.Value;
        }

        // On unless the streamer turned it off: a streamer who connects Kick should not have to find a switch
        // before commands work in their Kick chat (owner 2026-12-19). It still needs the chat permission.
        public bool IsChatOn(Guid userId) => gameData.GetUserProperty(userId, ChatEnabledProperty) != "0";

        /// <summary>The Kick login has given the bot permission to post in its chat.</summary>
        public bool HasChatPermission(Guid userId)
        {
            var a = gameData.GetUserAccess(userId, "kick");
            return a != null && !string.IsNullOrEmpty(a.RefreshToken) && (a.Scope ?? "").Split(' ', '+').Contains(ChatScope);
        }

        /// <summary>Keeps the tokens of a Kick sign-in or connect, so the bot can post with them later.</summary>
        public void SaveTokens(Guid userId, RavenNest.Kick.KickRequests.KickAuth auth)
        {
            if (auth == null || string.IsNullOrEmpty(auth.access_token)) return;
            var a = gameData.GetUserAccess(userId, "kick");
            if (a == null) return;
            a.AccessToken = auth.access_token;
            if (!string.IsNullOrEmpty(auth.refresh_token)) a.RefreshToken = auth.refresh_token;
            if (!string.IsNullOrEmpty(auth.scope)) a.Scope = auth.scope;
            a.TokenType = auth.token_type;
            a.ExpiresIn = DateTime.UtcNow.AddSeconds(Math.Max(60, auth.expires_in)).ToString("o");
            a.Updated = DateTime.UtcNow;
        }

        public async Task<bool> SetChatOnAsync(Guid userId, bool on)
        {
            if (on && !HasChatPermission(userId)) return false;
            gameData.SetUserProperty(userId, ChatEnabledProperty, on ? "1" : "0");
            var a = gameData.GetUserAccess(userId, "kick");
            if (a == null) return !on;
            subscribedChecked.TryRemove(a.PlatformId, out _);
            if (on) await EnsureSubscribedAsync(userId);
            else await UnsubscribeAsync(a.PlatformId);
            return true;
        }

        /// <summary>
        ///     A streamer's game session started: makes sure Kick sends us their chat, and gives the bot their token so game
        ///     messages reach Kick chat before anybody there has typed.
        /// </summary>
        public async Task SessionStartedAsync(Guid userId)
        {
            try
            {
                if (!IsChatOn(userId)) return;
                await EnsureSubscribedAsync(userId);
                var a = gameData.GetUserAccess(userId, "kick");
                var token = await GetUserTokenAsync(userId);
                if (a == null || token == null) return;
                // no sender and no text: the bot only keeps the token
                await ravenbot.SendKickChatAsync(userId.ToString(), token, a.PlatformId, "session-" + Guid.NewGuid().ToString("N"), "", "", "", "", "", "");
            }
            catch (Exception exc)
            {
                logger.LogError("Kick chat: game start for " + userId + " failed: " + exc.Message);
            }
        }

        /// <summary>
        ///     Kick was just connected (or signed in with): subscribe now, not at the next game start. A streamer whose
        ///     game was already running when they connected Kick got no subscription, so their Kick chat stayed silent.
        /// </summary>
        public Task KickConnectedAsync(Guid userId) => SessionStartedAsync(userId);

        /// <summary>Makes sure Kick sends us the streamer's chat.</summary>
        public async Task EnsureSubscribedAsync(Guid userId)
        {
            try
            {
                if (!IsChatOn(userId)) return;
                var a = gameData.GetUserAccess(userId, "kick");
                if (a == null || !long.TryParse(a.PlatformId, out var broadcasterId)) return;
                if (subscribedChecked.TryGetValue(a.PlatformId, out var at) && DateTime.UtcNow - at < TimeSpan.FromMinutes(30)) return;

                var token = await GetAppTokenAsync();
                if (token == null) return;

                var list = await SendAsync(HttpMethod.Get, ApiUrl + "public/v1/events/subscriptions?broadcaster_user_id=" + broadcasterId, token, null);
                if (list.Ok && JObject.Parse(list.Body)["data"] is JArray subs &&
                    subs.Any(s => (string)s["event"] == "chat.message.sent" && (string)s["method"] == "webhook"))
                {
                    subscribedChecked[a.PlatformId] = DateTime.UtcNow;
                    return;
                }

                var body = new JObject
                {
                    ["events"] = new JArray(new JObject { ["name"] = "chat.message.sent", ["version"] = 1 }),
                    ["method"] = "webhook",
                    ["broadcaster_user_id"] = broadcasterId
                };
                var r = await SendAsync(HttpMethod.Post, ApiUrl + "public/v1/events/subscriptions", token, body.ToString(Formatting.None));
                var error = r.Ok ? (string)(JObject.Parse(r.Body)["data"] as JArray)?.FirstOrDefault()?["error"] : r.Body;
                if (r.Ok && string.IsNullOrEmpty(error))
                {
                    subscribedChecked[a.PlatformId] = DateTime.UtcNow;
                    logger.LogInformation("Kick chat: subscribed to the chat of " + a.PlatformUsername + " (" + broadcasterId + ")");
                }
                else
                {
                    logger.LogError("Kick chat: could not subscribe to the chat of " + a.PlatformUsername + " (" + broadcasterId + "): " + (int)r.Status + " " + error);
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Kick chat: subscribing failed: " + exc.Message);
            }
        }

        public class KickChannelInfo
        {
            public string Slug { get; set; }
            public string Title { get; set; }
            public bool IsLive { get; set; }
            public string Thumbnail { get; set; }
            public DateTime? StartedAt { get; set; }
            public DateTime Fetched { get; set; }
        }

        private readonly ConcurrentDictionary<string, KickChannelInfo> channels = new();

        private static DateTime? ParseTime(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null) return null;
            if (t.Type == JTokenType.Date) return ((DateTime)t).ToUniversalTime();
            return DateTime.TryParse((string)t, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var d) && d.Year > 2000 ? d : null;
        }

        /// <summary>
        ///     Kick channels by broadcaster id (slug, title, live, thumbnail) for the streams pages. Asked with the app
        ///     token, 50 at a time, kept a minute; when Kick does not answer the last known answer is used.
        /// </summary>
        public async Task<IReadOnlyDictionary<string, KickChannelInfo>> GetChannelsAsync(IEnumerable<string> broadcasterIds)
        {
            var result = new Dictionary<string, KickChannelInfo>();
            var ids = broadcasterIds.Where(x => !string.IsNullOrEmpty(x) && x.All(char.IsDigit)).Distinct().ToList();
            var missing = new List<string>();
            foreach (var id in ids)
            {
                if (channels.TryGetValue(id, out var c)) result[id] = c;
                if (c == null || DateTime.UtcNow - c.Fetched > TimeSpan.FromMinutes(1)) missing.Add(id);
            }
            if (missing.Count == 0) return result;
            try
            {
                var token = await GetAppTokenAsync();
                if (token == null) return result;
                foreach (var chunk in missing.Chunk(50))
                {
                    var r = await SendAsync(HttpMethod.Get, ApiUrl + "public/v1/channels?" + string.Join("&", chunk.Select(x => "broadcaster_user_id=" + x)), token, null);
                    if (!r.Ok || JObject.Parse(r.Body)["data"] is not JArray data) continue;
                    foreach (var x in data)
                    {
                        var id = (string)x["broadcaster_user_id"];
                        if (string.IsNullOrEmpty(id)) continue;
                        var info = new KickChannelInfo
                        {
                            Slug = (string)x["slug"],
                            Title = (string)x["stream_title"],
                            IsLive = (bool?)x["stream"]?["is_live"] ?? false,
                            Thumbnail = (string)x["stream"]?["thumbnail"],
                            StartedAt = ParseTime(x["stream"]?["start_time"]),
                            Fetched = DateTime.UtcNow
                        };
                        channels[id] = info;
                        result[id] = info;
                    }
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Kick channels: " + exc.Message);
            }
            return result;
        }

        private async Task UnsubscribeAsync(string broadcasterId)
        {
            try
            {
                var token = await GetAppTokenAsync();
                if (token == null) return;
                var list = await SendAsync(HttpMethod.Get, ApiUrl + "public/v1/events/subscriptions?broadcaster_user_id=" + broadcasterId, token, null);
                if (!list.Ok || JObject.Parse(list.Body)["data"] is not JArray subs) return;
                var ids = subs.Where(s => (string)s["event"] == "chat.message.sent").Select(s => (string)s["id"]).Where(x => !string.IsNullOrEmpty(x)).ToList();
                if (ids.Count == 0) return;
                var q = string.Join("&", ids.Select(x => "id=" + Uri.EscapeDataString(x)));
                await SendAsync(HttpMethod.Delete, ApiUrl + "public/v1/events/subscriptions?" + q, token, null);
            }
            catch (Exception exc)
            {
                logger.LogError("Kick chat: unsubscribing failed: " + exc.Message);
            }
        }

        /// <summary>
        ///     A webhook from Kick: checks the signature, drops repeats and hands chat messages to the bot. False when the
        ///     signature is wrong (answered 401 so a forged call learns nothing).
        /// </summary>
        public async Task<bool> HandleWebhookAsync(string messageId, string timestamp, string signature, string eventType, string body)
        {
            if (string.IsNullOrEmpty(messageId) || string.IsNullOrEmpty(signature) || body == null)
            {
                logger.LogWarning("Kick webhook: missing id, signature or body (type " + eventType + ").");
                return false;
            }
            if (!await VerifyAsync(messageId, timestamp, body, signature))
            {
                logger.LogWarning("Kick webhook: bad signature (type " + eventType + ", id " + messageId + ").");
                return false;
            }

            Sweep();
            if (!seen.TryAdd(messageId, DateTime.UtcNow)) { logger.LogInformation("Kick webhook: repeat " + messageId + "."); return true; }
            if (eventType != "chat.message.sent") { logger.LogInformation("Kick webhook: " + eventType + " ignored."); return true; }

            try
            {
                var m = JObject.Parse(body);
                var broadcasterId = (string)m["broadcaster"]?["user_id"];
                var sender = m["sender"];
                var content = (string)m["content"];
                if (string.IsNullOrEmpty(broadcasterId) || sender == null || string.IsNullOrWhiteSpace(content)) { logger.LogInformation("Kick webhook: chat message without broadcaster, sender or text."); return true; }

                // each drop says why, so a silent Kick chat can be read from the log (no message text, no tokens)
                var streamer = gameData.GetUserByKickId(broadcasterId);
                if (streamer == null) { logger.LogInformation("Kick chat: broadcaster " + broadcasterId + " has no account, dropped."); return true; }
                if (!IsChatOn(streamer.Id)) { logger.LogInformation("Kick chat: " + streamer.UserName + " has Kick chat off, dropped."); return true; }
                // only while the streamer's game runs; the bot has nothing to do with it otherwise
                if (!gameData.HasActiveSession(streamer.Id)) { logger.LogInformation("Kick chat: " + streamer.UserName + " has no game running, dropped."); return true; }

                var token = await GetUserTokenAsync(streamer.Id);
                if (token == null) { logger.LogWarning("Kick chat: no usable token for " + streamer.UserName + ", dropped."); return true; }

                var senderId = (string)sender["user_id"];
                var badges = (sender["identity"]?["badges"] as JArray)?.Select(b => ((string)b["type"] ?? "").ToLowerInvariant()).ToList() ?? new List<string>();
                var flags = new StringBuilder();
                if (senderId == broadcasterId || badges.Contains("broadcaster")) flags.Append('b');
                if (badges.Contains("moderator")) flags.Append('m');
                if (badges.Contains("subscriber") || badges.Contains("founder")) flags.Append('s');
                if (badges.Contains("vip")) flags.Append('v');

                var username = (string)sender["username"] ?? "";
                await ravenbot.SendKickChatAsync(
                    streamer.Id.ToString(),
                    token,
                    broadcasterId,
                    (string)m["message_id"] ?? messageId,
                    senderId ?? "",
                    username.ToLowerInvariant(),
                    username,
                    (string)sender["identity"]?["username_color"] ?? "",
                    flags.ToString(),
                    content.Length > 1000 ? content.Substring(0, 1000) : content);
                logger.LogInformation("Kick chat: " + streamer.UserName + " <- " + username + (content.StartsWith("!") ? " (command)" : "") + ", passed to the bot.");
            }
            catch (Exception exc)
            {
                logger.LogError("Kick chat: could not read a chat message: " + exc.Message);
            }
            return true;
        }

        private void Sweep()
        {
            if (DateTime.UtcNow - lastSweep < TimeSpan.FromMinutes(5)) return;
            lastSweep = DateTime.UtcNow;
            foreach (var kv in seen)
                if (DateTime.UtcNow - kv.Value > TimeSpan.FromMinutes(30)) seen.TryRemove(kv.Key, out _);
        }

        // Kick signs "{message id}.{timestamp}.{body}" with RSA SHA-256 (PKCS#1 v1.5); the key may rotate, so a failure
        // fetches it again once before saying no.
        private async Task<bool> VerifyAsync(string messageId, string timestamp, string body, string signature)
        {
            byte[] sig;
            try { sig = Convert.FromBase64String(signature); } catch { return false; }
            var data = Encoding.UTF8.GetBytes(messageId + "." + timestamp + "." + body);
            for (var attempt = 0; attempt < 2; ++attempt)
            {
                var key = await GetPublicKeyAsync(force: attempt > 0);
                if (key == null) return false;
                try
                {
                    if (key.VerifyData(data, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) return true;
                }
                catch { }
                if (DateTime.UtcNow - publicKeyFetched < TimeSpan.FromMinutes(1)) break;
            }
            return false;
        }

        /// <summary>For a local test only: checks with this key instead of Kick's.</summary>
        internal void UseTestKey(RSA key)
        {
            publicKey = key;
            publicKeyFetched = DateTime.UtcNow.AddYears(1);
        }

        private async Task<RSA> GetPublicKeyAsync(bool force)
        {
            if (!force && publicKey != null && DateTime.UtcNow - publicKeyFetched < TimeSpan.FromHours(6)) return publicKey;
            if (publicKeyFetched > DateTime.UtcNow) return publicKey; // a test key
            try
            {
                var r = await SendAsync(HttpMethod.Get, ApiUrl + "public/v1/public-key", null, null);
                if (!r.Ok) return publicKey;
                // the docs show both a JSON answer (data.public_key) and a bare PEM
                var pem = r.Body.TrimStart().StartsWith("{") ? (string)JObject.Parse(r.Body)["data"]?["public_key"] : r.Body;
                if (string.IsNullOrEmpty(pem)) return publicKey;
                var rsa = RSA.Create();
                rsa.ImportFromPem(pem);
                publicKey = rsa;
                publicKeyFetched = DateTime.UtcNow;
            }
            catch (Exception exc)
            {
                logger.LogError("Kick chat: could not fetch Kick's public key: " + exc.Message);
            }
            return publicKey;
        }

        private async Task<string> GetAppTokenAsync()
        {
            if (appToken != null && DateTime.UtcNow < appTokenExpires) return appToken;
            await tokenMutex.WaitAsync();
            try
            {
                if (appToken != null && DateTime.UtcNow < appTokenExpires) return appToken;
                var r = await PostFormAsync(IdUrl + "oauth/token", new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = settings.KickClientId,
                    ["client_secret"] = settings.KickClientSecret,
                });
                if (!r.Ok)
                {
                    logger.LogError("Kick chat: no app token: " + (int)r.Status);
                    return null;
                }
                var j = JObject.Parse(r.Body);
                appToken = (string)j["access_token"];
                appTokenExpires = DateTime.UtcNow.AddSeconds(Math.Max(120, (int?)j["expires_in"] ?? 3600) - 60);
                return appToken;
            }
            finally
            {
                tokenMutex.Release();
            }
        }

        /// <summary>The streamer's Kick token for the bot to post with, refreshed when it is about to run out.</summary>
        public async Task<string> GetUserTokenAsync(Guid userId)
        {
            var a = gameData.GetUserAccess(userId, "kick");
            if (a == null || string.IsNullOrEmpty(a.AccessToken)) return null;
            if (DateTime.TryParse(a.ExpiresIn, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expires) &&
                expires - DateTime.UtcNow > TimeSpan.FromMinutes(10))
                return a.AccessToken;
            if (string.IsNullOrEmpty(a.RefreshToken)) return a.AccessToken;

            await tokenMutex.WaitAsync();
            try
            {
                if (DateTime.TryParse(a.ExpiresIn, null, System.Globalization.DateTimeStyles.RoundtripKind, out expires) &&
                    expires - DateTime.UtcNow > TimeSpan.FromMinutes(10))
                    return a.AccessToken;

                var r = await PostFormAsync(IdUrl + "oauth/token", new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["client_id"] = settings.KickClientId,
                    ["client_secret"] = settings.KickClientSecret,
                    ["refresh_token"] = a.RefreshToken,
                });
                if (!r.Ok)
                {
                    // the streamer took the permission back (or the refresh token is gone): chat stays off until they
                    // connect Kick again, and the website says so
                    logger.LogError("Kick chat: could not refresh the token of " + a.PlatformUsername + ": " + (int)r.Status);
                    if (r.Status == HttpStatusCode.BadRequest || r.Status == HttpStatusCode.Unauthorized)
                    {
                        a.RefreshToken = null;
                        a.Scope = null;
                    }
                    return null;
                }
                SaveTokens(userId, JsonConvert.DeserializeObject<RavenNest.Kick.KickRequests.KickAuth>(r.Body));
                return a.AccessToken;
            }
            finally
            {
                tokenMutex.Release();
            }
        }

        private readonly record struct Answer(bool Ok, HttpStatusCode Status, string Body);

        private static async Task<Answer> SendAsync(HttpMethod method, string url, string bearer, string json)
        {
            using var req = new HttpRequestMessage(method, url);
            if (bearer != null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
            if (json != null) req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            using var res = await http.SendAsync(req);
            return new Answer(res.IsSuccessStatusCode, res.StatusCode, await res.Content.ReadAsStringAsync());
        }

        private static async Task<Answer> PostFormAsync(string url, Dictionary<string, string> form)
        {
            using var res = await http.PostAsync(url, new FormUrlEncodedContent(form));
            return new Answer(res.IsSuccessStatusCode, res.StatusCode, await res.Content.ReadAsStringAsync());
        }
    }
}
