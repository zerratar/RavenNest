using System;

namespace RavenNest.Models
{
    /// <summary>
    /// Whose birthday cake it is today, and which one (an easter egg, the game's docs/easter-eggs.md). Shared by the
    /// server and the game. Days are "MM-dd"; a birth year is never asked for: the cakes are counted from the year the
    /// account was made, one for every birthday it has seen.
    /// </summary>
    public static class BirthdayCalendar
    {
        /// <summary>
        /// Which cake it is today: 1 the first year, 2 the second. 0: no cake today. A birthday on 29 February is held
        /// on 28 February in the years that have no 29th.
        /// </summary>
        /// <param name="day">"MM-dd", or empty for nobody.</param>
        /// <param name="firstYear">The year of the first cake (<see cref="FirstYear"/>).</param>
        /// <param name="today">The streamer's own date.</param>
        public static int PartyToday(string day, int firstYear, DateTime today)
        {
            if (!TryDay(day, out var month, out var date) || firstYear <= 0 || today.Year < firstYear) return 0;
            if (month == 2 && date == 29 && !DateTime.IsLeapYear(today.Year)) date = 28;
            return today.Month == month && today.Day == date ? today.Year - firstYear + 1 : 0;
        }

        /// <summary>The year of the first birthday on or after a day (the day the account was made). 0 without a birthday.</summary>
        public static int FirstYear(string day, DateTime from)
        {
            if (!TryDay(day, out var month, out var date)) return 0;
            if (month == 2 && date == 29 && !DateTime.IsLeapYear(from.Year)) date = 28;
            return month > from.Month || month == from.Month && date >= from.Day ? from.Year : from.Year + 1;
        }

        /// <summary>Reads "MM-dd"; false for anything that is not a day of the year.</summary>
        public static bool TryDay(string day, out int month, out int date)
        {
            month = date = 0;
            if (day == null || day.Length != 5 || day[2] != '-') return false;
            if (!int.TryParse(day.Substring(0, 2), out var m) || !int.TryParse(day.Substring(3), out var d)) return false;
            if (m < 1 || m > 12 || d < 1 || d > DateTime.DaysInMonth(2024, m)) return false; // 2024 has a 29 February
            month = m;
            date = d;
            return true;
        }
    }
}
