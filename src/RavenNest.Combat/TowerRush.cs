using System;
using System.Collections.Generic;
using System.Globalization;

namespace RavenNest.Combat
{
    /// <summary>
    ///     The tower boss rush (the game's docs/tower-rush-and-auto-design.md, approved by the owner 2026-12-13): the
    ///     group fights the stream's beaten bosses one after another, lowest part first, with a short countdown and a
    ///     short break between them. A boss that is still away is skipped and picked up by a sweep at the end once it is
    ///     back; the rush never reads a Tower Boss Scroll by itself. It pays the plain repeat rewards (TowerRepeat). The
    ///     numbers and the order are here so they can be tested; the game runs the rush (TowerManager.Rush).
    /// </summary>
    public static class TowerRush
    {
        /// <summary>The countdown before each boss of a rush (the climb's is Tower.BossCountdownSeconds); no intro plays.</summary>
        public const int CountdownSeconds = 20;

        /// <summary>The least break after a boss fell before the group goes on to the next.</summary>
        public const int BreakSeconds = 10;

        /// <summary>The break is at least the boss's fall (its cutscene) and this much more.</summary>
        public const double FallMargin = 1.5;

        /// <summary>
        ///     The least time between two won fights of a rush: an older server refuses a clear within 30 s of the last
        ///     one, so the game never sends two closer than this.
        /// </summary>
        public const int MinWinGapSeconds = 32;

        /// <summary>How long the group may take to gather on a boss's part (loaded and nobody still on the way).</summary>
        public const int GatherSeconds = 30;

        /// <summary>Losses on one boss that end the rush: one retry after the first, the second ends it.</summary>
        public const int MaxLosses = 2;

        /// <summary>Seconds with nobody on the rush's part (or on the way to it) before the rush ends.</summary>
        public const int EmptySeconds = 30;

        /// <summary>About how long a mini boss and a floor boss take in a rush, all in (move, countdown, fight, break).</summary>
        public const double MiniBossMinutes = 2, FloorBossMinutes = 3;

        /// <summary>The high end of the estimate against its low end (slow fights, a retry or two).</summary>
        public const double EstimateSpread = 1.2;

        /// <summary>
        ///     Where a rush starts when no range is given: the first part of the floor the Legendaries start on (3-1),
        ///     or the tower's first part when the stream has not beaten that far yet.
        /// </summary>
        public static int DefaultFrom(int highestBeaten) => highestBeaten >= Legendary.TowerStep ? Legendary.TowerStep : 1;

        /// <summary>The break after a won fight whose fall (its cutscene) takes <paramref name="fallSeconds"/>.</summary>
        public static double BreakAfter(double fallSeconds) => Math.Max(BreakSeconds, fallSeconds + FallMargin);

        /// <summary>
        ///     The earliest the next countdown may start after a win at <paramref name="wonAt"/> (seconds on any clock):
        ///     the countdown and any fight after it then keep the next win at least <see cref="MinWinGapSeconds"/> away.
        /// </summary>
        public static double CountdownNotBefore(double wonAt) => wonAt + MinWinGapSeconds - CountdownSeconds;

        /// <summary>
        ///     The next boss of a rush over the steps <paramref name="from"/> to <paramref name="to"/>: the lowest step at
        ///     or after <paramref name="cursor"/> that is not done and is back (<paramref name="backIn"/> gives 0 for a
        ///     boss that is back, more for one still away, less than 0 for one not beaten); else the sweep, the lowest
        ///     one from the start of the range that was passed while it was away and is back now; 0 when none is left.
        /// </summary>
        public static int Next(int from, int to, int cursor, ICollection<int> done, Func<int, int> backIn)
        {
            if (backIn == null || from > to) return 0;
            for (var s = Math.Max(from, cursor); s <= to; s++)
                if ((done == null || !done.Contains(s)) && backIn(s) == 0) return s;
            for (var s = from; s <= to; s++)
                if ((done == null || !done.Contains(s)) && backIn(s) == 0) return s;
            return 0;
        }

        /// <summary>The bosses of a range that are back now, lowest first.</summary>
        public static List<int> Back(int from, int to, Func<int, int> backIn)
        {
            var list = new List<int>();
            if (backIn == null) return list;
            for (var s = from; s <= to; s++) if (backIn(s) == 0) list.Add(s);
            return list;
        }

        /// <summary>The beaten bosses of a range that are still away, lowest first.</summary>
        public static List<int> Away(int from, int to, Func<int, int> backIn)
        {
            var list = new List<int>();
            if (backIn == null) return list;
            for (var s = from; s <= to; s++) if (backIn(s) > 0) list.Add(s);
            return list;
        }

        /// <summary>The boss of a range that is back soonest, 0 when none is away; <paramref name="seconds"/> is when.</summary>
        public static int NextBack(int from, int to, Func<int, int> backIn, out int seconds)
        {
            seconds = 0;
            var best = 0;
            if (backIn == null) return 0;
            for (var s = from; s <= to; s++)
            {
                var left = backIn(s);
                if (left <= 0 || (best != 0 && left >= seconds)) continue;
                best = s;
                seconds = left;
            }
            return best;
        }

        /// <summary>About how many minutes a rush over these bosses takes, at the low end.</summary>
        public static int EstimateMinutes(IEnumerable<int> steps)
        {
            var minutes = 0.0;
            if (steps != null) foreach (var s in steps) minutes += Tower.IsFloorBoss(s) ? FloorBossMinutes : MiniBossMinutes;
            return (int)Math.Round(minutes);
        }

        /// <summary>The high end of the estimate for a rush whose low end is <paramref name="minutes"/>.</summary>
        public static int EstimateMaxMinutes(int minutes) => (int)Math.Ceiling(minutes * EstimateSpread);

        /// <summary>A rush's length for chat and its banner: "42:05", "1:24:10".</summary>
        public static string Duration(double seconds)
        {
            var whole = Math.Max(0, (int)Math.Round(seconds));
            var h = whole / 3600;
            var m = whole / 60 % 60;
            var s = whole % 60;
            return h > 0
                ? h.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture)
                : m.ToString(CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        ///     The range chat asks for after !tower rush, as steps, capped at the highest beaten part: nothing (the
        ///     default, <see cref="DefaultFrom"/> on), "all" (from 1-1), "4" or "floor 4" (that floor's parts), "3-1"
        ///     (from that part on), "3-1 4-10" or "3-1 to 4-10" (between the two; a floor as the second is its last part).
        ///     False when it is none of these, a place does not exist, or nothing beaten is in it.
        /// </summary>
        public static bool TryParseRange(string text, int highestBeaten, out int from, out int to)
        {
            from = 0; to = 0;
            highestBeaten = Math.Min(highestBeaten, Tower.TopFloor);
            if (highestBeaten < 1) return false;
            var words = (text ?? "").Trim().ToLowerInvariant().Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            var places = new List<string>();
            for (var i = 0; i < words.Length; i++)
            {
                var w = words[i];
                if (w == "to" || w == "until" || w == "-" || w == "..") continue;
                // "floor 4" is "4"
                if ((w == "floor" || w == "f") && i + 1 < words.Length) continue;
                places.Add(w);
            }
            if (places.Count == 0)
            {
                from = DefaultFrom(highestBeaten);
                to = highestBeaten;
                return true;
            }
            if (places.Count == 1 && places[0] == "all")
            {
                from = 1;
                to = highestBeaten;
                return true;
            }
            if (places.Count > 2) return false;
            // "3 1" is the part 3-1, not floors 1 to 3 backwards: players typed it for 3-1 and got a rush from the start
            // ending there (Discord 2026-12-14). Two floors going down is never what anyone means.
            if (places.Count == 2 && places[0].IndexOf('-') < 0 && places[1].IndexOf('-') < 0
                && int.TryParse(places[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                && int.TryParse(places[1], NumberStyles.None, CultureInfo.InvariantCulture, out var second) && second < first)
            {
                places = new List<string> { places[0] + "-" + places[1] };
            }
            if (!Place(places[0], true, out from)) return false;
            if (places.Count == 2)
            {
                if (!Place(places[1], false, out to)) return false;
                if (to < from) { var t = to; to = from; from = t; }
            }
            else
            {
                // a floor alone is its parts; a part alone is from there on
                to = places[0].IndexOf('-') < 0 ? Tower.LastStep(int.Parse(places[0], CultureInfo.InvariantCulture)) : highestBeaten;
            }
            to = Math.Min(to, highestBeaten);
            return from >= 1 && from <= to;
        }

        // "3-1" a part, "4" a floor (its first part as the start, its last as the end)
        private static bool Place(string word, bool start, out int step)
        {
            step = 0;
            var dash = word.IndexOf('-');
            if (dash < 0)
            {
                if (!int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out var floor) || Tower.FloorInfo(floor) == null) return false;
                step = start ? Tower.FirstStep(floor) : Tower.LastStep(floor);
                return step > 0;
            }
            if (!int.TryParse(word.Substring(0, dash), NumberStyles.None, CultureInfo.InvariantCulture, out var f)
                || !int.TryParse(word.Substring(dash + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var p)) return false;
            step = Tower.StepOf(f, p);
            return step > 0;
        }
    }
}
