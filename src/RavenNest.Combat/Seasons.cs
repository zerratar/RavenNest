using System;

namespace RavenNest.Combat
{
    /// <summary>
    ///     The seasonal events and when they run (month and day, from and to, both included, in UTC). Shared by the
    ///     server (decor that unlocks by streaming, seasonal quests and chains, seasonal drops) and the game (the
    ///     festival's snow and look), so both start and end an event at the same moment wherever the streamer lives
    ///     (the game's docs/winter-festival-design.md, 2026-12-05).
    /// </summary>
    public static class Seasons
    {
        public const string Halloween = "halloween";
        public const string Christmas = "christmas";

        public static readonly (string Key, int FromMonth, int FromDay, int ToMonth, int ToDay)[] Events =
        {
            (Halloween, 10, 15, 11, 5),
            (Christmas, 12, 1, 1, 6),
        };

        /// <summary>Whether an event runs at a time (read as UTC).</summary>
        public static bool IsRunning(string ev, DateTime utc)
        {
            foreach (var e in Events)
            {
                if (e.Key != ev) continue;
                var day = utc.Month * 100 + utc.Day;
                var from = e.FromMonth * 100 + e.FromDay;
                var to = e.ToMonth * 100 + e.ToDay;
                return from <= to ? day >= from && day <= to : day >= from || day <= to; // christmas runs over new year
            }
            return false;
        }

        /// <summary>Whether an event runs now.</summary>
        public static bool IsRunning(string ev) => IsRunning(ev, DateTime.UtcNow);

        /// <summary>The event that runs at a time, or null.</summary>
        public static string Running(DateTime utc)
        {
            foreach (var e in Events) if (IsRunning(e.Key, utc)) return e.Key;
            return null;
        }
    }
}
