using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     Clan quests (docs/clan-quests-design.md in the game repository). For now step 1 only: what every clan member does
    ///     is counted per player and week and shown to nobody, so the goals can be set from what clans really do. Heard
    ///     through <see cref="QuestTracker"/>, as every other quest.
    /// </summary>
    public class ClanQuestManager : IDisposable
    {
        /// <summary>Weeks kept, the running one included.</summary>
        private const int WeeksKept = 10;
        private const int SaveSeconds = 120;

        private const int Gathered = 0, Defeated = 1, Made = 2, Raids = 3, Dungeons = 4, TowerBosses = 5, Kinds = 6;

        /// <summary>What was counted since it was last written, so a gathering round does not touch the database's rows.</summary>
        private sealed class Tally
        {
            public readonly long[] Counts = new long[Kinds];
            public int Days;
        }

        private readonly GameData gameData;
        private readonly ILogger<ClanQuestManager> logger;
        private readonly Timer timer;
        private readonly object writing = new object();
        private readonly object counting = new object();
        private Dictionary<(Guid Clan, Guid User, string Week), Tally> tallies = new Dictionary<(Guid, Guid, string), Tally>();
        private string cleanedWeek;

        public ClanQuestManager(GameData gameData, ILogger<ClanQuestManager> logger)
        {
            this.gameData = gameData;
            this.logger = logger;
            QuestTracker.ClanListener = this;
            timer = new Timer(_ => Write(), null, SaveSeconds * 1000, SaveSeconds * 1000);
        }

        /// <summary>Something a character did; what does not count for a clan is left out.</summary>
        public void Progress(Character character, string objective, long amount)
        {
            if (character == null || amount <= 0) return;
            var kind = KindOf(objective);
            if (kind < 0) return;
            var membership = gameData.GetClanMembership(character.Id);
            if (membership == null) return;

            var now = DateTime.UtcNow;
            var key = (membership.ClanId, character.UserId, QuestManager.WeekOf(now));
            lock (counting)
            {
                if (!tallies.TryGetValue(key, out var tally)) tallies[key] = tally = new Tally();
                tally.Counts[kind] += amount;
                tally.Days |= DayBit(now);
            }
        }

        internal static int KindOf(string objective) => objective switch
        {
            QuestManager.Gather => Gathered,
            QuestManager.Kill => Defeated,
            QuestManager.Craft or QuestManager.Cook or QuestManager.Brew => Made,
            QuestManager.Raid => Raids,
            QuestManager.Dungeon => Dungeons,
            QuestManager.TowerClear => TowerBosses,
            _ => -1,
        };

        /// <summary>Monday is bit 0, as the ISO week begins.</summary>
        internal static int DayBit(DateTime utc) => 1 << (((int)utc.DayOfWeek + 6) % 7);

        /// <summary>Adds what was counted to the rows the server saves.</summary>
        public void Write()
        {
            lock (writing)
            {
                try
                {
                    Dictionary<(Guid Clan, Guid User, string Week), Tally> counted;
                    lock (counting)
                    {
                        counted = tallies;
                        tallies = new Dictionary<(Guid, Guid, string), Tally>();
                    }

                    foreach (var (key, tally) in counted)
                    {
                        var row = gameData.GetClanActivity(key.Clan).FirstOrDefault(x => x.UserId == key.User && x.Week == key.Week);
                        var made = row == null;
                        row ??= new ClanActivity { Id = Guid.NewGuid(), ClanId = key.Clan, UserId = key.User, Week = key.Week };
                        row.Gathered += tally.Counts[Gathered];
                        row.Defeated += tally.Counts[Defeated];
                        row.Made += tally.Counts[Made];
                        row.Raids += tally.Counts[Raids];
                        row.Dungeons += tally.Counts[Dungeons];
                        row.TowerBosses += tally.Counts[TowerBosses];
                        row.Days |= tally.Days;
                        if (made) gameData.Add(row);
                    }

                    CleanUp();
                }
                catch (Exception exc)
                {
                    logger.LogError("Could not write what the clans did: " + exc);
                }
            }
        }

        // once a week: the weeks nobody asks for anymore go
        private void CleanUp()
        {
            var week = QuestManager.WeekOf(DateTime.UtcNow);
            if (cleanedWeek == week) return;
            cleanedWeek = week;
            // "2026-W52" sorts by time as it is
            var oldest = QuestManager.WeekOf(DateTime.UtcNow.AddDays(-7 * (WeeksKept - 1)));
            var old = gameData.GetClanActivity().Where(x => string.CompareOrdinal(x.Week, oldest) < 0).ToList();
            foreach (var row in old) gameData.Remove(row);
        }

        public void Dispose()
        {
            timer.Dispose();
            Write();
        }
    }
}
