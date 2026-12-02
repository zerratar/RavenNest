using System;
using System.Threading.Tasks;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     Lets something outside the server ask for a refresh of the generated facts now, and
    ///     keeps it from asking too often.
    /// </summary>
    /// <remarks>
    ///     The community bot asks when the owner announces a release, so the release's notes are
    ///     facts within a minute rather than at GitHub's next hour (<see cref="GameReleaseNotes"/>).
    ///     A refresh asked for here reads the release list from GitHub whatever the hour says, and
    ///     GitHub allows the server's address 60 questions an hour, so this is the one way a caller
    ///     could use them up: at most one refresh every <see cref="Least"/>, and none while the
    ///     one asked for before is still running.
    ///
    ///     <para>
    ///     The caller is not kept waiting: the refresh runs by itself, and the fact API's health
    ///     says when the last one finished.
    ///     </para>
    /// </remarks>
    public class KnowledgeRefreshGate
    {
        /// <summary>The least time between two refreshes asked for from outside.</summary>
        public static readonly TimeSpan Least = TimeSpan.FromMinutes(2);

        private readonly Func<string, Task> refresh;
        private readonly Func<DateTime> utcNow;
        private readonly object mutex = new object();

        private DateTime lastUtc = DateTime.MinValue;
        private Task running;

        /// <param name="refresh">Runs the refresh. Given why it was asked for, for the log.</param>
        /// <param name="utcNow">The clock. The tests have their own.</param>
        public KnowledgeRefreshGate(Func<string, Task> refresh, Func<DateTime> utcNow = null)
        {
            this.refresh = refresh ?? throw new ArgumentNullException(nameof(refresh));
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        ///     Starts a refresh and returns at once, or says how long to wait when one was asked
        ///     for less than <see cref="Least"/> ago or is still running.
        /// </summary>
        public bool TryStart(string reason, out TimeSpan wait)
        {
            lock (mutex)
            {
                var now = utcNow();
                var since = now - lastUtc;

                if (since < Least)
                {
                    wait = Least - since;
                    return false;
                }

                if (running != null && !running.IsCompleted)
                {
                    wait = TimeSpan.FromSeconds(30);
                    return false;
                }

                lastUtc = now;
                running = Run(reason);
                wait = TimeSpan.Zero;
                return true;
            }
        }

        /// <summary>The refresh last asked for, finished or not. For the tests.</summary>
        public Task Running
        {
            get { lock (mutex) return running ?? Task.CompletedTask; }
        }

        private Task Run(string reason)
        {
            // On the pool, so the caller's request ends now. Whatever goes wrong in it is the
            // refresh's to report: nobody waits for this task, and a failed one must not be a
            // reason to refuse the next.
            return Task.Run(async () =>
            {
                try
                {
                    await refresh(reason);
                }
                catch
                {
                }
            });
        }
    }
}
