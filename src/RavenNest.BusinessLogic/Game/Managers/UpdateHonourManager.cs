using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.DataModels;
using RavenNest.Models;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// Honours for streams that update quickly (the user, 2026-11-04: a carrot for the background download and the
    /// automatic install). When a stream starts on the newest release: the first stream in the world on that version
    /// keeps the record for good (a Trailblazer), and every stream within ten minutes of the release going up on GitHub
    /// is an Early Bird. Both count up over the releases into titles for the streamer's own characters, as the story
    /// lines' titles do. The website's download page lists who was first on each version.
    /// </summary>
    /// <remarks>
    /// Kept as streamer unlocks: "update_first_0.9.7.0a" and "update_early_0.9.7.0a" (the release's version), and the
    /// titles as "title_trailblazer_1" and "title_earlybird_1". The counts are how many of those a streamer has. Only
    /// the server can tell when a stream started and what it runs, so neither can be claimed early. Game administrators
    /// can be Early Birds but never take a version's first place: they have the build before anyone else.
    /// </remarks>
    public class UpdateHonourManager
    {
        public const string FirstPrefix = "update_first_";
        public const string EarlyPrefix = "update_early_";

        /// <summary>How soon after the release a stream must start on it to be an Early Bird.</summary>
        public static readonly TimeSpan EarlyWindow = TimeSpan.FromMinutes(10);

        /// <summary>Releases from before the honours existed do not count: nobody raced for them.</summary>
        private static readonly DateTime CountsFrom = new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc);

        private static readonly (int Count, string Title)[] TrailblazerTitles = { (1, "title_trailblazer_1"), (3, "title_trailblazer_2"), (10, "title_trailblazer_3") };
        private static readonly (int Count, string Title)[] EarlyBirdTitles = { (1, "title_earlybird_1"), (5, "title_earlybird_2"), (20, "title_earlybird_3") };

        /// <summary>How long a stream on a version the server has not seen yet waits for the release to be seen.</summary>
        private static readonly TimeSpan PendingFor = TimeSpan.FromMinutes(30);

        private readonly GameData gameData;
        private readonly ILogger<UpdateHonourManager> logger;
        private readonly object mutex = new object();

        // streams that started on a version newer than the newest release the server had seen: the release went up a
        // moment ago and the watcher had not looked yet (the owner, 2026-11-29: two of a streamer's accounts started on
        // 0.9.7.0a minutes before the server saw it and got nothing; the third, started just after, was "first")
        private readonly List<(DataModels.GameSession Session, DataModels.User User, string Version, DateTime Started)> pending =
            new List<(DataModels.GameSession, DataModels.User, string, DateTime)>();

        public UpdateHonourManager(GameData gameData, ILogger<UpdateHonourManager> logger)
        {
            this.gameData = gameData;
            this.logger = logger;
            GameReleaseWatcher.ReleaseSeen += ReleaseSeen;
        }

        /// <summary>A stream started on the given version: any honour it earned, told to the game.</summary>
        public void SessionStarted(DataModels.GameSession session, DataModels.User user, string clientVersion)
        {
            try
            {
                if (session == null || user == null || string.IsNullOrEmpty(clientVersion)) return;
                var release = GameReleaseWatcher.Latest;
                if (release == null || Newer(clientVersion, release.Version))
                {
                    // a version the server has not seen: honoured as of now once the watcher sees the release
                    lock (mutex)
                    {
                        pending.RemoveAll(p => DateTime.UtcNow - p.Started > PendingFor || p.User.Id == user.Id);
                        pending.Add((session, user, clientVersion, DateTime.UtcNow));
                    }
                    GameReleaseWatcher.CheckSoon();
                    // seen in the meantime: nothing would wake the stream up again
                    var seen = GameReleaseWatcher.Latest;
                    if (seen != null && !Newer(clientVersion, seen.Version)) ReleaseSeen(seen);
                    return;
                }
                Honour(session, user, clientVersion, release, DateTime.UtcNow);
            }
            catch (Exception exc)
            {
                logger.LogError("Update honours failed for " + user?.UserName + ": " + exc);
            }
        }

        /// <summary>The watcher saw a new release: the streams that were already on it, in the order they started.</summary>
        private void ReleaseSeen(GameReleaseWatcher.LatestRelease release)
        {
            List<(DataModels.GameSession Session, DataModels.User User, string Version, DateTime Started)> waiting;
            lock (mutex)
            {
                waiting = pending.Where(p => string.Equals(p.Version, release.Version, StringComparison.OrdinalIgnoreCase)).OrderBy(p => p.Started).ToList();
                pending.RemoveAll(p => waiting.Contains(p) || DateTime.UtcNow - p.Started > PendingFor);
            }
            foreach (var p in waiting)
            {
                try { Honour(p.Session, p.User, p.Version, release, p.Started); }
                catch (Exception exc) { logger.LogError("Update honours failed for " + p.User?.UserName + ": " + exc); }
            }
        }

        private static bool Newer(string version, string than) =>
            GameVersion.TryParse(version, out var a) && GameVersion.TryParse(than, out var b) && a > b;

        /// <summary>The honours of a stream that started on the newest release at <paramref name="started"/>.</summary>
        private void Honour(DataModels.GameSession session, DataModels.User user, string clientVersion, GameReleaseWatcher.LatestRelease release, DateTime started)
        {
            if (!string.Equals(release.Version, clientVersion, StringComparison.OrdinalIgnoreCase)) return;
            if (release.Published < CountsFrom) return;

            var now = started;
            var since = now - release.Published;
            var honour = new UpdateHonour { Version = release.Version, Minutes = Math.Max(0, (int)Math.Floor(since.TotalMinutes)) };
            var titles = new List<string>();

            lock (mutex)
            {
                var mine = gameData.GetStreamerUnlocks(user.Id);
                if (since >= TimeSpan.Zero && since <= EarlyWindow && !mine.Any(u => u.Key == EarlyPrefix + release.Version))
                {
                    Add(user.Id, EarlyPrefix + release.Version, now, release);
                    honour.Early = true;
                    titles.AddRange(NewTitles(user.Id, EarlyPrefix, EarlyBirdTitles, now));
                }

                var firstKey = FirstPrefix + release.Version;
                if (!user.IsAdmin.GetValueOrDefault() && !gameData.GetAllStreamerUnlocks().Any(u => u.Key == firstKey))
                {
                    Add(user.Id, firstKey, now, release);
                    honour.First = true;
                    titles.AddRange(NewTitles(user.Id, FirstPrefix, TrailblazerTitles, now));
                }

                honour.EarlyCount = gameData.GetStreamerUnlocks(user.Id).Count(u => u.Key.StartsWith(EarlyPrefix, StringComparison.Ordinal));
                honour.FirstCount = gameData.GetStreamerUnlocks(user.Id).Count(u => u.Key.StartsWith(FirstPrefix, StringComparison.Ordinal));
            }

            if (!honour.Early && !honour.First) return;
            honour.NewTitles = titles.ToArray();
            logger.LogInformation((user.DisplayName ?? user.UserName) + " updated to " + release.Version + " after " + honour.Minutes + " min" +
                (honour.First ? ", the first stream on it" : "") + (honour.Early ? ", an Early Bird" : "") +
                (DateTime.UtcNow - started > TimeSpan.FromSeconds(5) ? " (started before the server saw the release)" : "") + ".");
            gameData.EnqueueGameEvent(gameData.CreateSessionEvent(GameEventType.UpdateHonour, session, honour));
        }

        /// <summary>
        ///     0.9.7.0a's honours as they should have been (the owner, 2026-11-29): hotair10 started on it at 15:46:08Z and
        ///     ravenftl at 15:48:20Z, before the release watcher saw the release at 15:48:53Z, so both got nothing, and
        ///     ravenmmo (15:48:56Z) became the first stream. All three are one streamer's accounts. hotair10 gets the first
        ///     place and an Early Bird, ravenftl an Early Bird, ravenmmo keeps its Early Bird; the titles follow the counts.
        ///     Runs at every start and does nothing once done (the times come from the server's logs).
        /// </summary>
        public void CorrectFirstOf0970()
        {
            try
            {
                const string version = "0.9.7.0a";
                var published = new DateTime(2026, 11, 29, 15, 43, 55, DateTimeKind.Utc);
                var hotair = gameData.GetUser(new Guid("1e2ec4b1-da6c-49e0-b444-d68f0fa3e4ec"));
                var ftl = gameData.GetUser(new Guid("8517f054-effc-4d73-b7a9-144448d087f7"));
                if (hotair == null || ftl == null) return;

                lock (mutex)
                {
                    var firstKey = FirstPrefix + version;
                    var earlyKey = EarlyPrefix + version;
                    var first = gameData.GetAllStreamerUnlocks().FirstOrDefault(u => u.Key == firstKey);
                    if (first != null && first.StreamerUserId == hotair.Id) return; // done
                    var mmo = first != null ? gameData.GetUser(first.StreamerUserId) : null;
                    if (first != null && !string.Equals(mmo?.UserName, "ravenmmo", StringComparison.OrdinalIgnoreCase)) return; // someone else: leave it

                    var hotairAt = new DateTime(2026, 11, 29, 15, 46, 8, DateTimeKind.Utc);
                    var ftlAt = new DateTime(2026, 11, 29, 15, 48, 20, DateTimeKind.Utc);
                    var changes = new List<string>();

                    if (first != null)
                    {
                        gameData.Remove(first);
                        changes.Add("ravenmmo's first place removed");
                        // a title it no longer has the count for goes as well
                        var firsts = gameData.GetStreamerUnlocks(mmo.Id).Count(u => u.Key.StartsWith(FirstPrefix, StringComparison.Ordinal));
                        foreach (var (need, title) in TrailblazerTitles)
                        {
                            if (firsts >= need) continue;
                            var held = gameData.GetStreamerUnlocks(mmo.Id).FirstOrDefault(u => u.Key == title);
                            if (held == null) continue;
                            gameData.Remove(held);
                            changes.Add("ravenmmo's " + title + " removed");
                        }
                    }

                    Grant(hotair, firstKey, hotairAt, published, changes);
                    Grant(hotair, earlyKey, hotairAt, published, changes);
                    Grant(ftl, earlyKey, ftlAt, published, changes);
                    foreach (var t in NewTitles(hotair.Id, FirstPrefix, TrailblazerTitles, hotairAt)) changes.Add(hotair.UserName + " got title_" + t);
                    foreach (var t in NewTitles(hotair.Id, EarlyPrefix, EarlyBirdTitles, hotairAt)) changes.Add(hotair.UserName + " got title_" + t);
                    foreach (var t in NewTitles(ftl.Id, EarlyPrefix, EarlyBirdTitles, ftlAt)) changes.Add(ftl.UserName + " got title_" + t);
                    logger.LogWarning("0.9.7.0a's honours corrected: " + string.Join("; ", changes) + ".");
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Correcting 0.9.7.0a's honours failed: " + exc);
            }
        }

        private void Grant(DataModels.User user, string key, DateTime at, DateTime published, List<string> changes)
        {
            if (gameData.GetStreamerUnlocks(user.Id).Any(u => u.Key == key)) return;
            var minutes = Math.Max(0, (int)Math.Floor((at - published).TotalMinutes));
            gameData.Add(new StreamerUnlock { Id = Guid.NewGuid(), StreamerUserId = user.Id, Key = key, Source = "update:" + minutes, Created = at });
            changes.Add(user.UserName + " got " + key);
        }

        /// <summary>The website: each version's first stream, newest first, with how many Early Birds it had.</summary>
        public IReadOnlyList<UpdateHonourRecord> GetFirsts(int max = 50)
        {
            var unlocks = gameData.GetAllStreamerUnlocks();
            var early = unlocks.Where(u => u.Key.StartsWith(EarlyPrefix, StringComparison.Ordinal))
                .GroupBy(u => u.Key.Substring(EarlyPrefix.Length)).ToDictionary(g => g.Key, g => g.Count());
            return unlocks.Where(u => u.Key.StartsWith(FirstPrefix, StringComparison.Ordinal))
                .OrderByDescending(u => u.Created)
                .Take(max)
                .Select(u =>
                {
                    var version = u.Key.Substring(FirstPrefix.Length);
                    var streamer = gameData.GetUser(u.StreamerUserId);
                    return new UpdateHonourRecord
                    {
                        Version = version,
                        Streamer = streamer == null ? "?" : !string.IsNullOrEmpty(streamer.DisplayName) ? streamer.DisplayName : streamer.UserName,
                        StreamerLogin = streamer?.UserName,
                        Reached = u.Created,
                        Minutes = ParseMinutes(u.Source),
                        EarlyBirds = early.TryGetValue(version, out var n) ? n : 0,
                    };
                })
                .ToList();
        }

        /// <summary>A streamer's honours: how many first places and Early Birds.</summary>
        public (int Firsts, int EarlyBirds) GetCounts(Guid userId)
        {
            var mine = gameData.GetStreamerUnlocks(userId);
            return (mine.Count(u => u.Key.StartsWith(FirstPrefix, StringComparison.Ordinal)), mine.Count(u => u.Key.StartsWith(EarlyPrefix, StringComparison.Ordinal)));
        }

        private void Add(Guid userId, string key, DateTime now, GameReleaseWatcher.LatestRelease release)
        {
            // the minutes after the release go in the source, for the website's list
            var minutes = release != null ? Math.Max(0, (int)Math.Floor((now - release.Published).TotalMinutes)) : 0;
            gameData.Add(new StreamerUnlock { Id = Guid.NewGuid(), StreamerUserId = userId, Key = key, Source = "update:" + minutes, Created = now });
        }

        private IEnumerable<string> NewTitles(Guid userId, string prefix, (int Count, string Title)[] tiers, DateTime now)
        {
            var mine = gameData.GetStreamerUnlocks(userId);
            var count = mine.Count(u => u.Key.StartsWith(prefix, StringComparison.Ordinal));
            var earned = new List<string>();
            foreach (var (need, title) in tiers)
            {
                if (count < need || mine.Any(u => u.Key == title)) continue;
                gameData.Add(new StreamerUnlock { Id = Guid.NewGuid(), StreamerUserId = userId, Key = title, Source = "update", Created = now });
                earned.Add(title.Substring("title_".Length));
            }
            return earned;
        }

        private static int? ParseMinutes(string source) =>
            source != null && source.StartsWith("update:", StringComparison.Ordinal) && int.TryParse(source.Substring(7), out var m) ? m : (int?)null;
    }

    /// <summary>One version's first stream, for the website.</summary>
    public class UpdateHonourRecord
    {
        public string Version { get; set; }
        public string Streamer { get; set; }
        public string StreamerLogin { get; set; }
        public DateTime Reached { get; set; }
        public int? Minutes { get; set; }
        public int EarlyBirds { get; set; }
    }
}
