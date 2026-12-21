using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using RavenNest.Blazor.Services.Models;
using RavenNest.BusinessLogic;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Extensions;
using RavenNest.BusinessLogic.Game;
using RavenNest.Kick;
using RavenNest.Models;
using RavenNest.Sessions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace RavenNest.Blazor.Services
{
    public class AuthService : RavenNestService
    {
        private readonly ILogger<AuthService> logger;
        private readonly IRavenBotApiClient ravenbotApi;
        private readonly GameData gameData;
        private readonly IAuthManager authManager;
        private readonly PlayerManager playerManager;
        private readonly LogoService logoService;
        private readonly AppSettings settings;
        private readonly AccountLinks accountLinks;
        private readonly RavenNest.BusinessLogic.Kick.KickChat kickChat;

        // The page is prerendered, so the OAuth return runs twice: once while prerendering and once when the circuit
        // starts. A Kick code and a link ticket only work once, so the answer of the first run is kept for the second.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (object Value, DateTime Until)> onceAnswers = new();

        private static bool TryGetOnceAnswer<T>(string key, out T value) where T : class
        {
            value = null;
            if (string.IsNullOrEmpty(key) || !onceAnswers.TryGetValue(key, out var v) || v.Until < DateTime.UtcNow) return false;
            value = v.Value as T;
            return value != null;
        }

        private static T KeepOnceAnswer<T>(string key, T value) where T : class
        {
            var now = DateTime.UtcNow;
            foreach (var kv in onceAnswers) if (kv.Value.Until < now) onceAnswers.TryRemove(kv.Key, out _);
            if (!string.IsNullOrEmpty(key) && value != null) onceAnswers[key] = (value, now.AddMinutes(2));
            return value;
        }

        public AuthService(
            IOptions<AppSettings> settings,
            ILogger<AuthService> logger,
            IRavenBotApiClient ravenbotApi,
            GameData gameData,
            IAuthManager authManager,
            PlayerManager playerManager,
            IHttpContextAccessor accessor,
            SessionInfoProvider sessionInfoProvider,
            LogoService logoService,
            AccountLinks accountLinks,
            RavenNest.BusinessLogic.Kick.KickChat kickChat)
            : base(accessor, sessionInfoProvider)
        {
            this.kickChat = kickChat;
            this.accountLinks = accountLinks;
            this.logger = logger;
            this.ravenbotApi = ravenbotApi;
            this.gameData = gameData;
            this.authManager = authManager;
            this.playerManager = playerManager;
            this.logoService = logoService;
            this.settings = settings.Value;
        }

        public void Logout()
        {
            var session = Context.GetSessionId();
            sessionInfoProvider.Clear(session);
        }

        public bool HasActiveGameSession()
        {
            return GetActiveGameSession() != null;
        }

        public DataModels.GameSession GetActiveGameSession()
        {
            var session = GetSession();
            return gameData.GetActiveSessions().FirstOrDefault(x => x.UserId == session.UserId);
        }

        public async Task GrantPubSubAccessAsync(string accessToken)
        {
            var session = Context.GetSessionId();
            var result = await sessionInfoProvider.SetTwitchTokenAsync(session, accessToken);
            var user = await sessionInfoProvider.GetTwitchUserAsync(session, accessToken);
            if (user != null)
            {
                await playerManager.CreatePlayerIfNotExists(user.Id, "twitch", user.Login, "1");
                var u = gameData.GetUserByTwitchId(user.Id);
                if (u != null)
                {
                    if (u.Status >= 1)
                    {
                        return;
                    }

                    gameData.SetUserProperty(u.Id, UserProperties.Twitch_PubSub, accessToken);
                    //await ravenbotApi.SendTwitchPubSubAccessTokenAsync(user.Id, user.Login, accessToken);
                    await logoService.UpdateUserLogosAsync(user);
                    await ravenbotApi.UpdateUserSettingsAsync(u.Id);
                }
            }
        }

        public async Task<SessionInfo> KickLoginAsync(string code, string scope, string code_verifier, string code_challenge, string origin = null)
        {
            if (TryGetOnceAnswer<SessionInfo>("kick:" + code, out var earlier))
            {
                return earlier;
            }

            try
            {
                var session = Context.GetSessionId();

                // we need to get the access token to use

                // Must match the redirect_uri sent to the authorize endpoint exactly, or Kick
                // rejects the token exchange. Same origin resolution as GetKickLoginUrl.
                var redirectUrl = ResolveOrigin(origin) + "/login/kick";
                var kick = new KickRequests(code, scope, code_verifier, code_challenge, redirectUrl, settings.KickClientId, settings.KickClientSecret);
                var kickAuth = await kick.AuthenticateAsync();

                // Who this is, before anything goes into the session: a Kick login with no Ravenfall account is not signed
                // in (and no account is made for it). It has to be connected from an account first, on the Connected
                // accounts page. Kick viewers get their account from the bot when Kick chat opens.
                var kickUser = await GetKickUserDirectAsync(kickAuth.access_token);
                if (kickUser == null)
                {
                    return null;
                }

                if (gameData.GetUserByKickId(kickUser.Id.ToString()) == null)
                {
                    // Same email as one account (and that account has no Kick login yet): hold it for this browser.
                    // Signing in to that account with Twitch or its password connects Kick; the email alone signs nobody in.
                    var match = accountLinks.FindAccountByEmail(kickUser.Email);
                    if (match != null && gameData.GetUserAccess(match.Id, "kick") == null)
                    {
                        accountLinks.HoldKickSignIn(session, new HeldKickSignIn
                        {
                            UserId = match.Id,
                            AccountName = match.UserName,
                            KickId = kickUser.Id.ToString(),
                            KickName = kickUser.Name,
                            Picture = kickUser.ProfilePicture,
                            Auth = kickAuth
                        });
                        return KeepOnceAnswer("kick:" + code, new SessionInfo
                        {
                            KickNotLinked = true,
                            KickEmailAccount = match.UserName,
                            KickEmailAccountHasTwitch = gameData.GetUserAccess(match.Id, "twitch") != null,
                            KickEmailAccountHasPassword = !string.IsNullOrEmpty(match.PasswordHash)
                        });
                    }
                    return KeepOnceAnswer("kick:" + code, new SessionInfo { KickNotLinked = true });
                }

                var result = await sessionInfoProvider.SetKickTokenAsync(session, kickAuth.access_token);
                var sessionInfo = result.SessionInfo;
                var user = await sessionInfoProvider.GetKickUserAsync(session, kickAuth.access_token);
                if (user != null)
                {
                    var u = gameData.GetUserByKickId(user.Id.ToString());
                    if (u != null)
                    {
                        // store token that has access to reading channel point reward redeems?
                        // so we can tell the chat bot to use that when listening for rewards.

                        // u.Token = accessToken;
                        if (u.Status >= 1)
                        {
                            sessionInfo.Authenticated = false;
                            sessionInfo.AuthToken = null;
                            return sessionInfo;
                        }

                        // Same single path as the Twitch branch above, so both platforms leave the
                        // account in the same state.
                        var kickNameChanged = UserNameSync.Apply(gameData, u, "kick", user.Id.ToString(), user.Name, user.Name);
                        if (kickNameChanged)
                        {
                            sessionInfo.UserName = u.UserName;
                            sessionInfo.UserNameChanged = true;
                        }

                        // the bot posts in a streamer's Kick chat with these, refreshing them as they run out
                        kickChat.SaveTokens(u.Id, kickAuth);
                        _ = kickChat.KickConnectedAsync(u.Id);

                        sessionInfo.Patreon = ModelMapper.Map(gameData.GetPatreonUser(u.Id));

                        gameData.SetUserProperty(u.Id, UserProperties.Kick_AccessToken, kickAuth.access_token);

                        await ravenbotApi.UpdateUserSettingsAsync(u.Id);

                        // Only on an actual rename. Moves a live session to the renamed channel
                        // instead of leaving the bot in the old one until the next game restart.
                        if (kickNameChanged)
                        {
                            await ravenbotApi.PushUserNamesAsync(u.Id);
                        }

                        //await ravenbotApi.SendTwitchPubSubAccessTokenAsync(user.Id, user.Login, accessToken);
                    }

                    //await logoService.UpdateUserLogosAsync(user);
                }

                return sessionInfo;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>The Kick user a token belongs to, asked of Kick itself (never the user kept in the session).</summary>
        private async Task<KickRequests.KickUser> GetKickUserDirectAsync(string accessToken)
        {
            var json = await new KickRequests(accessToken, settings.KickClientId, settings.KickClientSecret).GetUserAsync();
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var u = JsonConvert.DeserializeObject<KickRequests.KickUserData>(json)?.Data?.FirstOrDefault();
                if (u != null && !u.HasId) { logger.LogError("Kick user without an id, refused."); return null; }
                return u;
            }
            catch { return null; }
        }

        private async Task<RavenNest.Twitch.TwitchRequests.TwitchUser> GetTwitchUserDirectAsync(string accessToken)
        {
            var json = await new RavenNest.Twitch.TwitchRequests(accessToken, settings.TwitchClientId, settings.TwitchClientSecret).GetUserAsync();
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonConvert.DeserializeObject<RavenNest.Twitch.TwitchRequests.TwitchUserData>(json)?.Data?.FirstOrDefault(); }
            catch { return null; }
        }

        /// <summary>
        ///     Where Connect sends the browser: the platform's sign in, with a one-time ticket for this account in the
        ///     state. The platform sends them back to /login/{platform}, which hands the result to <see cref="LinkTwitchAsync"/>
        ///     or <see cref="LinkKickAsync"/>.
        /// </summary>
        public string GetConnectUrl(string platform, string origin = null)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return null;
            platform = platform?.ToLowerInvariant();
            var ticket = accountLinks.CreateTicket(session.UserId, platform);
            var extra = new List<StateParameters> { new("link", ticket) };
            return platform switch
            {
                "twitch" => GetTwitchLoginUrl("connections", origin, extra),
                "kick" => GetKickLoginUrl("connections", origin, extra),
                _ => null
            };
        }

        public async Task<AccountLinkOutcome> LinkTwitchAsync(string accessToken, string ticket)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return new AccountLinkOutcome { Message = "You were signed out. Sign in and try again." };
            if (TryGetOnceAnswer<AccountLinkOutcome>("link:" + ticket, out var earlier)) return earlier;
            if (!accountLinks.TryUseTicket(ticket, session.UserId, "twitch")) return new AccountLinkOutcome { Message = "That took too long or came from another page. Try again." };
            var tu = string.IsNullOrEmpty(accessToken) ? null : await GetTwitchUserDirectAsync(accessToken);
            if (tu == null) return KeepOnceAnswer("link:" + ticket, new AccountLinkOutcome { Message = "Twitch did not tell us who you are. Try again." });
            var r = accountLinks.Link(session.UserId, "twitch", tu.Id, tu.Login, accessToken, null, tu.ProfileImageUrl);
            return KeepOnceAnswer("link:" + ticket, await FinishLinkAsync(r, "Twitch", tu.Login));
        }

        public async Task<AccountLinkOutcome> LinkKickAsync(string code, string scope, string code_verifier, string code_challenge, string ticket, string origin = null)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return new AccountLinkOutcome { Message = "You were signed out. Sign in and try again." };
            if (TryGetOnceAnswer<AccountLinkOutcome>("link:" + ticket, out var earlier)) return earlier;
            if (!accountLinks.TryUseTicket(ticket, session.UserId, "kick")) return new AccountLinkOutcome { Message = "That took too long or came from another page. Try again." };
            try
            {
                var redirectUrl = ResolveOrigin(origin) + "/login/kick";
                var kick = new KickRequests(code, scope, code_verifier, code_challenge, redirectUrl, settings.KickClientId, settings.KickClientSecret);
                var kickAuth = await kick.AuthenticateAsync();
                var ku = kickAuth == null ? null : await GetKickUserDirectAsync(kickAuth.access_token);
                if (ku == null) return KeepOnceAnswer("link:" + ticket, new AccountLinkOutcome { Message = "Kick did not tell us who you are. Try again." });
                var r = accountLinks.Link(session.UserId, "kick", ku.Id.ToString(), ku.Name, kickAuth.access_token, kickAuth.refresh_token, ku.ProfilePicture);
                if (r == AccountLinkResult.Linked || r == AccountLinkResult.AlreadyLinked)
                {
                    kickChat.SaveTokens(session.UserId, kickAuth);
                    _ = kickChat.KickConnectedAsync(session.UserId);
                }
                return KeepOnceAnswer("link:" + ticket, await FinishLinkAsync(r, "Kick", ku.Name));
            }
            catch (Exception exc)
            {
                logger.LogError("Kick link failed: " + exc.Message);
                return KeepOnceAnswer("link:" + ticket, new AccountLinkOutcome { Message = "Kick did not let us in. Try again." });
            }
        }

        private async Task<AccountLinkOutcome> FinishLinkAsync(AccountLinkResult r, string platformTitle, string name)
        {
            var o = new AccountLinkOutcome { Result = r };
            switch (r)
            {
                case AccountLinkResult.Linked: o.Message = platformTitle + " login " + name + " is connected."; break;
                case AccountLinkResult.AlreadyLinked: o.Message = platformTitle + " login " + name + " was already connected to this account."; break;
                case AccountLinkResult.PlatformTaken: o.Message = "This account already has a " + platformTitle + " login. Disconnect it first to connect " + name + "."; break;
                case AccountLinkResult.OtherAccount: o.Message = platformTitle + " login " + name + " has its own Ravenfall account."; break;
                default: o.Message = "That did not work. Try again."; break;
            }

            if (r == AccountLinkResult.Linked)
            {
                // the connections shown in the session come from the logins, so store it again
                var sid = Context.GetSessionId();
                await sessionInfoProvider.StoreAsync(sid);
                var uid = GetSession()?.UserId;
                if (uid != null && uid != Guid.Empty)
                {
                    await ravenbotApi.UpdateUserSettingsAsync(uid.Value);
                    await ravenbotApi.PushLoginsAsync(uid.Value);
                }
            }
            return o;
        }

        public AccountUnlinkResult Disconnect(string platform)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return AccountUnlinkResult.NotLinked;
            var r = accountLinks.Unlink(session.UserId, platform);
            if (r == AccountUnlinkResult.Done)
            {
                _ = sessionInfoProvider.StoreAsync(Context.GetSessionId());
                // the settings file still named the login, so the bot kept sending its chat to this account
                _ = ravenbotApi.UpdateUserSettingsAsync(session.UserId);
            }
            return r;
        }

        public IReadOnlyList<DataModels.UserAccess> GetMyLogins()
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return Array.Empty<DataModels.UserAccess>();
            return gameData.GetUserAccess(session.UserId);
        }

        public KickChatState GetMyKickChat()
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return null;
            if (gameData.GetUserAccess(session.UserId, "kick") == null) return null;
            return new KickChatState
            {
                HasPermission = kickChat.HasChatPermission(session.UserId),
                On = kickChat.IsChatOn(session.UserId) && kickChat.HasChatPermission(session.UserId)
            };
        }

        public async Task<bool> SetMyKickChatAsync(bool on)
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return false;
            var ok = await kickChat.SetChatOnAsync(session.UserId, on);
            if (ok) await ravenbotApi.UpdateUserSettingsAsync(session.UserId);
            return ok;
        }

        public string GetMyPrimaryPlatform()
        {
            var session = GetSession();
            var user = session == null ? null : gameData.GetUser(session.UserId);
            return user == null ? null : UserNameSync.PrimaryPlatform(gameData, user);
        }

        public PendingAccountMerge GetMyPendingMerge()
        {
            var session = GetSession();
            if (session == null || !session.Authenticated) return null;
            return accountLinks.GetPendingMerge(session.UserId);
        }

        /// <summary>What merging the account of the login just connected would do, or null when no merge is waiting.</summary>
        public AccountMergePreview PreviewMyPendingMerge()
        {
            var m = GetMyPendingMerge();
            if (m == null) return null;
            return playerManager.PreviewAccountMerge(m.UserId, m.OtherUserId);
        }

        /// <summary>Merges the account the pending merge proved is yours into this one.</summary>
        public async Task<AccountMergeOutcome> MergeMyPendingAccountAsync(bool keepTheirVillage)
        {
            var m = GetMyPendingMerge();
            if (m == null) return new AccountMergeOutcome { Message = "That took too long. Connect the login again to merge." };
            var outcome = playerManager.MergeAccounts(m.UserId, m.OtherUserId, keepTheirVillage);
            if (outcome.Done)
            {
                accountLinks.ClearPendingMerge(m.UserId);
                await sessionInfoProvider.StoreAsync(Context.GetSessionId());
                // both files: the old account's still named the logins it gave up, and the bot kept sending its old
                // "@kick" name with Kick chat, which renamed the character (2026-12-21)
                try { await ravenbotApi.UpdateUserSettingsAsync(m.UserId); } catch { }
                try { await ravenbotApi.UpdateUserSettingsAsync(m.OtherUserId); } catch { }
                try { await ravenbotApi.PushLoginsAsync(m.UserId); } catch { }
            }
            return outcome;
        }

        public void DropMyPendingMerge()
        {
            var session = GetSession();
            if (session != null && session.Authenticated) accountLinks.ClearPendingMerge(session.UserId);
        }

        public async Task<SessionInfo> TwitchLoginAsync(string accessToken)
        {
            try
            {
                var session = Context.GetSessionId();
                var result = await sessionInfoProvider.SetTwitchTokenAsync(session, accessToken);
                var sessionInfo = result.SessionInfo;
                var user = await sessionInfoProvider.GetTwitchUserAsync(session, accessToken);
                if (user != null)
                {
                    await playerManager.CreatePlayerIfNotExists(user.Id, "twitch", user.Login, "1");
                    var u = gameData.GetUserByTwitchId(user.Id);
                    if (u != null)
                    {
                        // store token that has access to reading channel point reward redeems?
                        // so we can tell the chat bot to use that when listening for rewards.

                        // u.Token = accessToken;
                        if (u.Status >= 1)
                        {
                            sessionInfo.Authenticated = false;
                            sessionInfo.AuthToken = null;
                            return sessionInfo;
                        }

                        // One call keeps UserName, DisplayName, the access row and the character
                        // names in step. This used to update only some of them here and a different
                        // subset elsewhere, which is how accounts ended up half renamed.
                        var twitchNameChanged = UserNameSync.Apply(gameData, u, "twitch", user.Id, user.Login, user.DisplayName);
                        if (twitchNameChanged)
                        {
                            sessionInfo.UserName = u.UserName;
                            sessionInfo.UserNameChanged = true;
                        }

                        var twitchUserAccess = gameData.GetUserAccess(u.Id, "twitch");
                        if (twitchUserAccess != null)
                        {
                            twitchUserAccess.AccessToken = accessToken;
                            twitchUserAccess.Updated = System.DateTime.UtcNow;
                        }

                        sessionInfo.Patreon = ModelMapper.Map(gameData.GetPatreonUser(u.Id));
                        await ConnectHeldKickSignInAsync(session, u.Id, sessionInfo);

                        gameData.SetUserProperty(u.Id, UserProperties.Twitch_PubSub, accessToken);

                        await ravenbotApi.UpdateUserSettingsAsync(u.Id);

                        // Only on an actual rename. Moves a live session to the renamed channel
                        // instead of leaving the bot in the old one until the next game restart.
                        if (twitchNameChanged)
                        {
                            await ravenbotApi.PushUserNamesAsync(u.Id);
                        }

                        //await ravenbotApi.SendTwitchPubSubAccessTokenAsync(user.Id, user.Login, accessToken);
                    }

                    await logoService.UpdateUserLogosAsync(user);
                }

                return sessionInfo;
            }
            catch
            {
                return null;
            }
        }

        // The platform suffix is now handled by UserNameSync.GetPlatformSuffix, which keeps the
        // suffix instead of rebuilding the name with string replacement. The old approach stripped
        // every occurrence of the name, so an account like "abc@abcstream" lost the wrong part.

        public async Task<SessionInfo> LoginAsync(UserLoginModel model)
        {
            var id = SessionCookie.GetSessionId(Context);
            var auth = authManager.Authenticate(model.Username, model.Password);
            if (auth == null)
            {
                logger.LogError("Login for " + model.Username + " failed. " + nameof(IAuthManager.Authenticate) + " returned null.");
                return new SessionInfo { };
            }

            var user = gameData.GetUser(auth.UserId);
            if (user != null && user.Status >= 1)
            {
                return new SessionInfo() { Authenticated = false };
            }

            var result = await sessionInfoProvider.SetAuthTokenAsync(id, auth);
            if (result == null)
            {
                logger.LogError("Login for " + model.Username + " failed. " + nameof(SessionInfoProvider.SetAuthTokenAsync) + " returned null.");
                return new SessionInfo { };
            }

            result.SessionInfo.Patreon = ModelMapper.Map(gameData.GetPatreonUser(user.Id));
            await ConnectHeldKickSignInAsync(id, user.Id, result.SessionInfo);
            return result.SessionInfo;
        }

        /// <summary>The account a Kick sign in on this browser is waiting for (same email), or null.</summary>
        public HeldKickSignIn GetHeldKickSignIn() => accountLinks.PeekKickSignIn(Context.GetSessionId());

        /// <summary>
        ///     A Kick sign in on this browser matched this account by email; signing in to it proves it is theirs, so
        ///     Kick is connected now. Signing in to another account drops it.
        /// </summary>
        private async Task ConnectHeldKickSignInAsync(string browserSession, Guid userId, SessionInfo sessionInfo)
        {
            try
            {
                var held = accountLinks.TakeKickSignIn(browserSession);
                if (held == null || held.UserId != userId) return;
                var r = accountLinks.Link(userId, "kick", held.KickId, held.KickName, held.Auth?.access_token, held.Auth?.refresh_token, held.Picture);
                if (r != AccountLinkResult.Linked && r != AccountLinkResult.AlreadyLinked) return;
                kickChat.SaveTokens(userId, held.Auth);
                _ = kickChat.KickConnectedAsync(userId);
                await sessionInfoProvider.StoreAsync(browserSession);
                sessionInfo.KickConnected = held.KickName;
                logger.LogInformation("Kick login " + held.KickName + " connected by email match after signing in to " + held.AccountName + ".");
            }
            catch (Exception exc)
            {
                logger.LogError("Connecting a held Kick sign in failed: " + exc.Message);
            }
        }


        /// <summary>
        /// Works out the origin ("scheme://host:port") that an OAuth provider should send the user
        /// back to.
        /// </summary>
        /// <remarks>
        /// This is the reason signing in on localhost ended up at www.ravenfall.stream. These URLs
        /// are built from a button click, which in Blazor Server runs on the SignalR circuit rather
        /// than during an HTTP request, and <see cref="RavenNestService.Context"/> is null there.
        /// The host lookup silently fell through to the production fallback every time.
        ///
        /// <para>
        /// Callers running in a component pass NavigationManager.BaseUri, which is correct on the
        /// circuit. HttpContext is still used when there is one, and the production host remains
        /// the last resort.
        /// </para>
        ///
        /// <para>
        /// The scheme is taken from the request rather than hardcoded to https, because Twitch and
        /// Kick both allow http for localhost and that is exactly the case this needs to support.
        /// </para>
        /// </remarks>
        private string ResolveOrigin(string origin)
        {
            if (!string.IsNullOrEmpty(origin) &&
                Uri.TryCreate(origin, UriKind.Absolute, out var parsed))
            {
                return parsed.GetLeftPart(UriPartial.Authority);
            }

            var request = Context?.Request;
            if (request != null && request.Host.HasValue)
            {
                return request.Scheme + "://" + request.Host.Value;
            }

            return "https://www.ravenfall.stream";
        }

        public string GetTwitchLoginUrl(string redirectToAfterLogin = "", string origin = null, List<StateParameters> extraState = null)
        {
            //could move List to parameters for passing more parameters for twitch to give back. This is an odd way of doing it but bonus effect
            //of adding some protection against CSRF
            List<RavenNest.Models.StateParameters> StateParametersList = new();
            if (!string.IsNullOrEmpty(redirectToAfterLogin))
                StateParametersList.Add(new("redirect", redirectToAfterLogin));
            if (extraState != null)
                StateParametersList.AddRange(extraState);

            var baseUrl = ResolveOrigin(origin);

            return $"https://id.twitch.tv/oauth2/authorize?client_id={settings.TwitchClientId}&redirect_uri="
                    + $"{baseUrl}/login/twitch"
                    + "&response_type=token&scope=user:read:email+bits:read+channel:read:subscriptions+channel:read:redemptions"
                    + "&state=" + GetRandomizedBase64EncodedStateParameters(StateParametersList);
        }

        public string GetKickLoginUrl(string redirectToAfterLogin = "", string origin = null, List<StateParameters> extraState = null)
        {
            // Generate a new code verifier and code challenge for this login attempt.
            var codeVerifier = PkceUtil.GenerateCodeVerifier();
            var base64EncodedCodeChallenge = PkceUtil.GenerateCodeChallenge(codeVerifier);

            // (Store codeVerifier securely in the session or state to use later for token exchange)
            // chat:write lets the bot answer in the streamer's own Kick chat (Kick chat for the stream, Connected accounts)
            var scope = "user:read+chat:write+events:subscribe"; // the scopes ticked in the Kick app (no channel:read there)
            List<StateParameters> StateParametersList = new();
            if (!string.IsNullOrEmpty(redirectToAfterLogin))
            {
                StateParametersList.Add(new("redirect", redirectToAfterLogin));
            }

            StateParametersList.Add(new("code_verifier", codeVerifier));
            StateParametersList.Add(new("code_challenge", base64EncodedCodeChallenge));
            StateParametersList.Add(new("scope", scope));
            if (extraState != null)
                StateParametersList.AddRange(extraState);

            var baseUrl = ResolveOrigin(origin);
            var kickUrl = $"https://id.kick.com/oauth/authorize?client_id={settings.KickClientId}&redirect_uri="
                    + $"{baseUrl}/login/kick"
                    + "&response_type=code"
                    + "&scope=" + scope
                    + "&code_challenge=" + base64EncodedCodeChallenge
                    + "&code_challenge_method=S256"
                    + "&state=" + GetRandomizedBase64EncodedStateParameters(StateParametersList);

            return kickUrl;
        }


        //Create a 64BaseEncodedString of a JSON Object for Twitch to return back to us
        public string GetRandomizedBase64EncodedStateParameters(List<RavenNest.Models.StateParameters> stateParameters)
        {
            return authManager.GetRandomizedBase64EncodedStateParameters(stateParameters);
        }


        public List<RavenNest.Models.StateParameters> GetDecodedObjectFromState(string encodedState, string? sourceUrl = null)
        {
            return authManager.GetDecodedObjectFromState(encodedState, sourceUrl);
        }
    }

    public class KickChatState
    {
        /// <summary>Kick gave the bot permission to post in this channel's chat (the chat:write scope).</summary>
        public bool HasPermission { get; set; }
        public bool On { get; set; }
    }

    public class AccountLinkOutcome
    {
        public AccountLinkResult Result { get; set; } = AccountLinkResult.Invalid;
        public string Message { get; set; }
    }

    public class PkceUtil
    {
        // Generates a random code verifier (a high-entropy cryptographic random string)
        public static string GenerateCodeVerifier()
        {
            // 32 bytes gives us 256 bits of entropy which is plenty
            var randomBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Base64UrlEncode(randomBytes);
        }

        // Computes the code challenge based on the verifier by SHA256 hashing and base64-url encoding
        public static string GenerateCodeChallenge(string codeVerifier)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.ASCII.GetBytes(codeVerifier);
                var hashBytes = sha256.ComputeHash(bytes);
                return Base64UrlEncode(hashBytes);
            }
        }

        // Helper to perform base64 URL encoding
        private static string Base64UrlEncode(byte[] input)
        {
            var output = Convert.ToBase64String(input)
                .TrimEnd('=')          // Remove any trailing '='s
                .Replace('+', '-')     // 62nd char of encoding
                .Replace('/', '_');    // 63rd char of encoding
            return output;
        }
    }

}
