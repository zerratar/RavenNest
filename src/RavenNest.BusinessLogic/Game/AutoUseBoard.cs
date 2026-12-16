using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using RavenNest.BusinessLogic.Data;
using RavenNest.Models;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     What characters have on !auto use, for their page on the website (Discord, 2026-12-13). The game runs it and
    ///     keeps it (AutoUseManager); it sends its whole list on a change and every few minutes, and this only remembers
    ///     the last one in memory. A list that is not sent again (the game closed) is forgotten.
    /// </summary>
    public class AutoUseBoard
    {
        private static readonly TimeSpan KeptFor = TimeSpan.FromMinutes(12);
        private const int MostEach = 20;

        public sealed record Line(string Name, int Used, int Limit);

        private sealed record Kept(Guid SessionId, DateTime At, IReadOnlyList<Line> Lines);

        private readonly ConcurrentDictionary<Guid, Kept> byCharacter = new ConcurrentDictionary<Guid, Kept>();
        private readonly GameData gameData;

        public AutoUseBoard(GameData gameData)
        {
            this.gameData = gameData;
        }

        /// <summary>The session's whole list: a character of it that is not on the list any more has nothing on.</summary>
        public bool Report(SessionToken token, AutoUseReport report)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return false;
            var here = new HashSet<Guid>(gameData.GetActiveSessionCharacters(session).Select(c => c.Id));
            var now = DateTime.UtcNow;
            var sent = (report?.Entries ?? Array.Empty<AutoUseEntry>())
                .Where(e => e != null && here.Contains(e.CharacterId))
                .GroupBy(e => e.CharacterId)
                .ToDictionary(g => g.Key, g => g.Take(MostEach)
                    .Select(e => new Line(NameOf(e), Math.Max(0, e.Used), Math.Max(1, e.Limit)))
                    .Where(x => x.Name != null).ToList());

            foreach (var (id, lines) in sent)
                byCharacter[id] = new Kept(session.Id, now, lines);
            foreach (var (id, kept) in byCharacter)
                if ((kept.SessionId == session.Id && !sent.ContainsKey(id)) || now - kept.At > KeptFor)
                    byCharacter.TryRemove(id, out _);
            return true;
        }

        /// <summary>What the character uses by itself right now, in the game's order. Empty when nothing is known.</summary>
        public IReadOnlyList<Line> Of(Guid characterId) =>
            byCharacter.TryGetValue(characterId, out var kept) && DateTime.UtcNow - kept.At <= KeptFor ? kept.Lines : Array.Empty<Line>();

        // the name is looked up here, never taken from the game: it ends up on the website
        private string NameOf(AutoUseEntry entry) => entry.Kind switch
        {
            0 => "Raid Scroll",
            1 => "Dungeon Scroll",
            2 => gameData.GetItem(entry.ItemId)?.Name,
            _ => null,
        };
    }
}
