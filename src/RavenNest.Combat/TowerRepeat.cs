using System;
using System.Globalization;

namespace RavenNest.Combat
{
    /// <summary>
    ///     Fighting a tower boss again (the owner, 2026-11-30): every boss a stream has beaten comes back after a while
    ///     and can be fought again on its part, for a smaller reward, as often as the stream likes. A Tower Boss Scroll
    ///     calls all of them back at once. Every won fight is timed, and the fastest are kept per stream and in the world.
    ///     The numbers are here so the game (what it says and shows) and the server (what it allows and pays) agree.
    /// </summary>
    public static class TowerRepeat
    {
        /// <summary>Minutes before a mini boss is back after it fell.</summary>
        public const int MiniBossMinutes = 30;

        /// <summary>Minutes before the boss of every fifth part (two chest items on its first clear) is back.</summary>
        public const int FifthPartMinutes = 60;

        /// <summary>Minutes before a floor boss is back.</summary>
        public const int FloorBossMinutes = 120;

        /// <summary>How long the boss of this part (a step) stays away after it fell.</summary>
        public static TimeSpan Respawn(int step)
        {
            if (Tower.IsFloorBoss(step)) return TimeSpan.FromMinutes(FloorBossMinutes);
            var part = Tower.PartOf(step);
            return TimeSpan.FromMinutes(part > 0 && part % 5 == 0 ? FifthPartMinutes : MiniBossMinutes);
        }

        /// <summary>The seconds until a boss that fell at <paramref name="fell"/> is back; 0 when it is.</summary>
        public static int SecondsLeft(int step, DateTime fell, DateTime now)
        {
            var left = (fell + Respawn(step) - now).TotalSeconds;
            return left <= 0 ? 0 : (int)Math.Ceiling(left);
        }

        // ---- what a repeat kill pays ------------------------------------------------------------------------------

        /// <summary>A repeat kill's coins for each player, against the first clear's (which a world first doubles).</summary>
        public const double CoinShare = 0.5;

        /// <summary>A repeat kill's village coins, against the first clear's.</summary>
        public const double VillageShare = 0.25;

        /// <summary>The chance each player gets the chest's one item (and its egg roll) on a repeat kill; the first clear always gives it.</summary>
        public const double ChestChance = 0.5;

        /// <summary>The chest's items on a repeat kill: one, whatever the part (the first clear of a floor boss or a fifth part gives two).</summary>
        public const int ChestItems = 1;

        /// <summary>
        ///     How often a repeat kill counts for the rare finds (a Legendary, the Substitution attribute or its stone):
        ///     one in four. Their chances are tuned for each boss falling once; a stream that farms them would otherwise
        ///     find them many times as often.
        /// </summary>
        public const double RareShare = 0.25;

        /// <summary>A boss's trophies on a repeat kill, for each player (the first clear's is TowerLoot.TrophyChance).</summary>
        public const double TrophyChance = 0.05;

        /// <summary>
        ///     The chance a won boss fight leaves a Tower Boss Scroll, with one of those who fought: one roll for the
        ///     fight, whatever the crowd (the owner, 2026-12-01; it was 3% for each player). A stream that fights a lot
        ///     sees one about every ten fights, so the grind feeds itself a little.
        /// </summary>
        public const double ScrollChance = 0.10;

        /// <summary>The scroll's name, as the server makes the item and the game looks for it.</summary>
        public const string ScrollName = "Tower Boss Scroll";

        // ---- records -------------------------------------------------------------------------------------------------

        /// <summary>A won fight shorter than this is not a record (a report that cannot be right).</summary>
        public const double MinRecordSeconds = 10;

        /// <summary>A won fight's length as the game reports it, or null when it cannot be a real one.</summary>
        public static double? RecordSeconds(double reported)
        {
            if (double.IsNaN(reported) || reported < MinRecordSeconds || reported > Tower.BossTimeLimitSeconds + 30) return null;
            return Math.Round(reported, 1);
        }

        /// <summary>A fight's length for chat: "42.3 s", "1:42", "12:05".</summary>
        public static string Time(double seconds)
        {
            if (seconds < 60) return seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
            var whole = (int)Math.Round(seconds);
            return (whole / 60).ToString(CultureInfo.InvariantCulture) + ":" + (whole % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>A wait for chat: "45 min", "1 h 20 min", "under a minute".</summary>
        public static string Wait(int seconds)
        {
            if (seconds <= 0) return "now";
            var minutes = (int)Math.Ceiling(seconds / 60.0);
            if (minutes <= 1) return "under a minute";
            if (minutes < 60) return minutes.ToString(CultureInfo.InvariantCulture) + " min";
            var h = minutes / 60;
            var m = minutes % 60;
            return h.ToString(CultureInfo.InvariantCulture) + " h" + (m > 0 ? " " + m.ToString(CultureInfo.InvariantCulture) + " min" : "");
        }
    }
}
