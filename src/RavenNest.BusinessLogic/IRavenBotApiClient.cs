using System.Threading.Tasks;

namespace RavenNest.BusinessLogic
{
    public interface IRavenBotApiClient
    {
        Task UpdateUserSettingsAsync(System.Guid userId);

        /// <summary>
        /// Sends a single user setting to the bot over the network.
        /// </summary>
        /// <remarks>
        /// The bot and Ravenfall do not share a filesystem in production, so writing the settings
        /// file only reaches a bot running on the same machine. This goes over the same HTTP
        /// transport as the other bot calls, with its retry and host failover.
        /// </remarks>
        Task SendUserSettingAsync(System.Guid userId, string key, string value);

        /// <summary>
        /// Sends the current name fields to the bot so it can move a live session to the renamed
        /// channel. Call only when a name actually changed; this is not free and the paths that
        /// would otherwise call it run on every player join.
        /// </summary>
        Task PushUserNamesAsync(System.Guid userId);

        /// <summary>
        /// Sends the account's name and login ids to the bot, so a login that moved here (a merge or a new connection)
        /// is looked up as this account. Only for those rare changes.
        /// </summary>
        Task PushLoginsAsync(System.Guid userId);

        /// <summary>
        /// A server announcement for chat: the hosted bot says it once in every stream it is in (Twitch and Kick).
        /// Streams on a local bot do not get it.
        /// </summary>
        Task SendAnnouncementAsync(string message);

        /// <summary>
        /// Hands a Kick chat message (from Kick's webhook) to the bot, with the streamer's Kick token the bot answers with.
        /// </summary>
        Task SendKickChatAsync(string streamerUserId, string accessToken, string broadcasterId, string messageId,
            string senderId, string senderName, string senderDisplayName, string color, string flags, string content);
    }
}
