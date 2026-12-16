using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     Syncs the patrons with Patreon's own list (PatreonManager.Supporters.cs), for their tiers and the thank-you
    ///     boards: a few minutes after the start, then every 15 minutes, and soon after Patreon's webhook says something
    ///     changed (<see cref="AskForSync"/>). Only production may refresh the creator token; anywhere else an expired token
    ///     skips the sync (the token is in the database, and a local copy refreshing it could end production's link).
    /// </summary>
    public class PatreonSupporterWatcher : IHostedService, IDisposable
    {
        private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);
        // a pledge sends several webhooks at once, and anyone can call the address: wait a little, and never more often
        private static readonly TimeSpan AskedDelay = TimeSpan.FromSeconds(30);

        private static readonly SemaphoreSlim asked = new SemaphoreSlim(0, 1);
        private static readonly SemaphoreSlim running = new SemaphoreSlim(1, 1);

        private readonly ILogger<PatreonSupporterWatcher> logger;
        private readonly IPatreonManager patreonManager;
        private CancellationTokenSource cts;
        private Task worker;

        public PatreonSupporterWatcher(ILogger<PatreonSupporterWatcher> logger, IPatreonManager patreonManager)
        {
            this.logger = logger;
            this.patreonManager = patreonManager;
        }

        /// <summary>Production: no environment set, or "Production".</summary>
        public static bool IsProduction
        {
            get
            {
                var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
                return string.IsNullOrEmpty(env) || string.Equals(env, "Production", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>Something changed on Patreon: sync in half a minute instead of at the next round.</summary>
        public static void AskForSync()
        {
            try { if (asked.CurrentCount == 0) asked.Release(); }
            catch (SemaphoreFullException) { } // asked twice at once
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            worker = Task.Run(() => RunAsync(cts.Token));
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (cts == null) return;
            cts.Cancel();
            try { if (worker != null) await Task.WhenAny(worker, Task.Delay(Timeout.Infinite, cancellationToken)); }
            catch (OperationCanceledException) { }
        }

        private async Task RunAsync(CancellationToken token)
        {
            try { await Task.Delay(StartDelay, token); }
            catch (OperationCanceledException) { return; }
            while (!token.IsCancellationRequested)
            {
                await SyncOnceAsync(patreonManager, logger);
                try
                {
                    if (await asked.WaitAsync(Interval, token)) await Task.Delay(AskedDelay, token);
                }
                catch (OperationCanceledException) { return; }
            }
        }

        /// <summary>One sync, logged and kept for the admin page (also its "Sync now" button).</summary>
        public static async Task<string> SyncOnceAsync(IPatreonManager patreonManager, ILogger logger)
        {
            await running.WaitAsync();
            try
            {
                string result;
                try { result = await patreonManager.SyncSupportersAsync(IsProduction); }
                catch (Exception exc) { result = "failed: " + exc.Message; logger?.LogError(exc, "Patreon supporters sync failed"); }
                // every 15 minutes the same line would only fill the log
                if (result != patreonManager.LastSyncResult) logger?.LogInformation("Patreon supporters sync: " + result);
                patreonManager.LastSyncResult = result;
                patreonManager.LastSyncTime = DateTime.UtcNow;
                return result;
            }
            finally { running.Release(); }
        }

        public void Dispose() => cts?.Dispose();
    }
}
