using System;
using System.Globalization;

namespace RavenNest.Combat
{
    /// <summary>
    /// Timed item effects stack (v0.9.8; the owner, 2026-12-13): a potion, a food buff or a Ferry Scroll used while its
    /// effect still runs adds most of its time to what is left, not a fresh timer. The cut is the overfill: each extra use
    /// adds <see cref="Overfill"/> of its duration, so stacking ahead costs a quarter more items than using one when the
    /// last runs out, and stays a convenience (going away from the stream) rather than an edge for a crowd.
    /// The server decides (RavenNest PlayerManager.UseItem); the game words it with the same numbers.
    /// </summary>
    public static class EffectStacking
    {
        /// <summary>The share of an item's duration an extra use adds while the effect runs.</summary>
        public const double Overfill = 0.75;

        /// <summary>
        /// The most an effect can run, in seconds: 2 hours for now. The owner expects to raise it later (2026-12-13),
        /// since every extra hour already costs items; nothing else depends on the number.
        /// </summary>
        public const double MaxSeconds = 7200;

        /// <summary>Amounts closer than this are the same item's strength.</summary>
        private const double SameAmount = 1e-4;

        public enum Outcome
        {
            /// <summary>Nothing of the kind ran: the item's own duration.</summary>
            Fresh,
            /// <summary>The same strength ran: the time left plus the overfill.</summary>
            Extended,
            /// <summary>A weaker one ran: the stronger replaces it, at its own duration.</summary>
            Upgraded,
            /// <summary>A stronger one runs: nothing changes unless the player asked to swap (<see cref="Replaced"/>).</summary>
            Weaker,
            /// <summary>A stronger one ran and the player asked for the weaker anyway: the weaker at its own duration.</summary>
            Replaced,
            /// <summary>The extension would go past <see cref="MaxSeconds"/>: the time stays at the cap at most.</summary>
            Full,
        }

        /// <summary>
        /// What one use does to a running effect of its kind.
        /// </summary>
        /// <param name="remaining">Seconds the running effect has left (0 or less: none runs).</param>
        /// <param name="duration">The item's own duration in seconds.</param>
        /// <param name="current">The running effect's strength.</param>
        /// <param name="incoming">The item's strength.</param>
        /// <param name="replace">The player confirmed a weaker item over a stronger running one.</param>
        /// <param name="timeLeft">The effect's time left after the use (for <see cref="Weaker"/> and <see cref="Full"/>
        /// the running one's, capped).</param>
        public static Outcome Apply(double remaining, double duration, double current, double incoming, bool replace, out double timeLeft, double cap = MaxSeconds)
        {
            if (duration < 0 || double.IsNaN(duration)) duration = 0;
            if (double.IsNaN(remaining)) remaining = 0;
            if (remaining <= 0)
            {
                timeLeft = Math.Min(duration, cap);
                return Outcome.Fresh;
            }

            if (incoming > current + SameAmount)
            {
                timeLeft = Math.Min(duration, cap);
                return Outcome.Upgraded;
            }

            if (incoming < current - SameAmount)
            {
                if (replace)
                {
                    timeLeft = Math.Min(duration, cap);
                    return Outcome.Replaced;
                }
                timeLeft = Math.Min(remaining, cap);
                return Outcome.Weaker;
            }

            var extended = remaining + Overfill * duration;
            if (extended > cap + 1e-6)
            {
                timeLeft = Math.Min(remaining, cap);
                return Outcome.Full;
            }

            timeLeft = extended;
            return Outcome.Extended;
        }

        /// <summary>Whether the use changed the effect (the item is spent for it).</summary>
        public static bool Changes(Outcome outcome) => outcome != Outcome.Weaker && outcome != Outcome.Full;

        /// <summary>How many more uses fit under the cap from a time left (0 when full).</summary>
        public static int UsesUntilFull(double remaining, double duration, double cap = MaxSeconds)
        {
            if (duration <= 0) return 0;
            if (remaining <= 0) return 1 + UsesUntilFull(Math.Min(duration, cap), duration, cap);
            var room = cap - remaining;
            return room < Overfill * duration - 1e-6 ? 0 : (int)Math.Floor((room + 1e-6) / (Overfill * duration));
        }

        /// <summary>
        /// The use argument the game sends with a timed item: "stack" (the game words a kept item, so the server may keep
        /// one; an older game sends nothing and gets the old replace), then what the server needs to stack it.
        /// <paramref name="ferrySeconds"/> is the stream's ferry boost left (the game keeps that timer, one for the whole
        /// stream), <paramref name="replace"/> the player's confirmation to swap a stronger running effect for this one.
        /// </summary>
        public static string UseArg(double ferrySeconds, bool replace)
        {
            var arg = "stack";
            if (ferrySeconds > 0) arg += ";ferry=" + Math.Round(ferrySeconds).ToString(CultureInfo.InvariantCulture);
            if (replace) arg += ";replace";
            return arg;
        }

        /// <summary>Reads <see cref="UseArg"/> back: false for anything else (no argument from an older game, an island for
        /// a tome, a skill for a book), which gets the old behavior.</summary>
        public static bool ParseUseArg(string arg, out double ferrySeconds, out bool replace)
        {
            ferrySeconds = 0;
            replace = false;
            if (string.IsNullOrWhiteSpace(arg)) return false;
            var stacks = false;
            foreach (var raw in arg.Split(';'))
            {
                var part = raw.Trim();
                if (part.Equals("stack", StringComparison.OrdinalIgnoreCase)) stacks = true;
                else if (part.Equals("replace", StringComparison.OrdinalIgnoreCase)) replace = true;
                else if (part.StartsWith("ferry=", StringComparison.OrdinalIgnoreCase)
                         && double.TryParse(part.Substring(6), NumberStyles.Float, CultureInfo.InvariantCulture, out var s)
                         && !double.IsNaN(s) && !double.IsInfinity(s))
                    ferrySeconds = Math.Max(0, Math.Min(s, MaxSeconds));
            }
            if (!stacks) { ferrySeconds = 0; replace = false; }
            return stacks;
        }
    }
}
