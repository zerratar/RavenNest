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
            // Halloween widened to October 1 (the owner's call of 2026-12-13: its shop opens with October)
            (Halloween, 10, 1, 11, 5),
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

        /// <summary>Is this a known event's key ("christmas").</summary>
        public static bool IsKnown(string ev)
        {
            foreach (var e in Events) if (string.Equals(e.Key, ev, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>The event's name for players: "winter festival", "Halloween festival".</summary>
        public static string Name(string ev)
        {
            switch ((ev ?? "").ToLowerInvariant())
            {
                case Christmas: return "winter festival";
                case Halloween: return "Halloween festival";
                default: return ev ?? "";
            }
        }

        /// <summary>
        ///     The run of an event that holds <paramref name="utc"/>, or else the next one: its first day and the moment it
        ///     is over (the day after its last day, at midnight UTC). For the website's countdown and the shop's dates.
        /// </summary>
        public static bool NextRun(string ev, DateTime utc, out DateTime start, out DateTime end)
        {
            start = end = default;
            foreach (var e in Events)
            {
                if (!string.Equals(e.Key, ev, StringComparison.OrdinalIgnoreCase)) continue;
                var crosses = e.FromMonth * 100 + e.FromDay > e.ToMonth * 100 + e.ToDay;
                // the run that started last year (christmas in January), this year's, and next year's: the first that is not over
                for (var year = utc.Year - 1; year <= utc.Year + 1; ++year)
                {
                    var from = new DateTime(year, e.FromMonth, e.FromDay, 0, 0, 0, DateTimeKind.Utc);
                    var to = new DateTime(crosses ? year + 1 : year, e.ToMonth, e.ToDay, 0, 0, 0, DateTimeKind.Utc).AddDays(1);
                    if (utc < to)
                    {
                        start = from;
                        end = to;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>A day of the year in words, as chat says it: "December 1", "January 6".</summary>
        public static string Day(int month, int day) =>
            System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(Math.Max(1, Math.Min(12, month))) + " " + day;

        /// <summary>An event's first and last day in words: ("December 1", "January 6").</summary>
        public static (string From, string To) Dates(string ev)
        {
            foreach (var e in Events)
            {
                if (string.Equals(e.Key, ev, StringComparison.OrdinalIgnoreCase)) return (Day(e.FromMonth, e.FromDay), Day(e.ToMonth, e.ToDay));
            }
            return ("", "");
        }

        /// <summary>The prefix of a shop window that follows an event (RedeemableItem.AvailableDateRange "season:christmas").</summary>
        public const string WindowPrefix = "season:";

        /// <summary>The event of a shop window ("season:christmas" is "christmas"), or null when it is not one.</summary>
        public static string FromWindow(string window)
        {
            if (string.IsNullOrWhiteSpace(window)) return null;
            var w = window.Trim();
            return w.StartsWith(WindowPrefix, StringComparison.OrdinalIgnoreCase) ? w.Substring(WindowPrefix.Length).Trim().ToLowerInvariant() : null;
        }

        /// <summary>The window text of an event, for the shop's rows: "season:christmas".</summary>
        public static string Window(string ev) => WindowPrefix + ev;

        /// <summary>
        ///     Is a shop row with this window open at a time (RedeemableItem.AvailableDateRange): empty is always open,
        ///     "season:christmas" while the event runs, "2026-12-01=>2027-01-06" from the first day to the last, both
        ///     included (a part left 0 is not looked at: "0-12-01=>0-01-06" is every year and crosses New Year), and one
        ///     date alone up to that day. An event that is not known is never open.
        /// </summary>
        public static bool IsWindowOpen(string window, DateTime utc)
        {
            if (string.IsNullOrWhiteSpace(window)) return true;
            var ev = FromWindow(window);
            if (ev != null) return IsKnown(ev) && IsRunning(ev, utc);

            var w = window.Trim();
            var arrow = w.IndexOf("=>", StringComparison.Ordinal);
            int y0 = 0, m0 = 0, d0 = 0, y1, m1, d1;
            if (arrow < 0) ParseDate(w, out y1, out m1, out d1);
            else
            {
                ParseDate(w.Substring(0, arrow), out y0, out m0, out d0);
                ParseDate(w.Substring(arrow + 2), out y1, out m1, out d1);
            }

            // a bound with a year is a moment
            if (y0 > 0 && utc < new DateTime(y0, Math.Max(1, m0), Math.Max(1, d0), 0, 0, 0, DateTimeKind.Utc)) return false;
            if (y1 > 0)
            {
                var last = new DateTime(y1, m1 > 0 ? m1 : 12, 1, 0, 0, 0, DateTimeKind.Utc);
                var over = d1 > 0 ? last.AddDays(d1) : last.AddMonths(1);
                if (utc >= over) return false;
            }
            if (y0 > 0 || y1 > 0) return true;

            // without years the window comes back every year, and one from December to January crosses New Year
            var today = utc.Month * 100 + utc.Day;
            var from = m0 > 0 ? m0 * 100 + Math.Max(1, d0) : 101;
            var to = m1 > 0 ? m1 * 100 + (d1 > 0 ? d1 : 31) : 1231;
            return from <= to ? today >= from && today <= to : today >= from || today <= to;
        }

        private static void ParseDate(string text, out int year, out int month, out int day)
        {
            year = month = day = 0;
            var parts = (text ?? "").Trim().Split('-');
            if (parts.Length > 0) int.TryParse(parts[0], out year);
            if (parts.Length > 1) int.TryParse(parts[1], out month);
            if (parts.Length > 2) int.TryParse(parts[2], out day);
        }
    }
}
