using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     Syncs the Patreon supporters for the thank-you boards (PatreonManager.Supporters.cs): a few minutes after
    ///     the start, then once a day. Only production may refresh the creator token; anywhere else an expired token
    ///     skips the sync (the token is in the database, and a local copy refreshing it could end production's link).
    /// </summary>
    public class PatreonSupporterWatcher : IHostedService, IDisposable
    {
        private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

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
                try { await Task.Delay(Interval, token); }
                catch (OperationCanceledException) { return; }
            }
        }

        /// <summary>One sync, logged and kept for the admin page (also its "Sync now" button).</summary>
        public static async Task<string> SyncOnceAsync(IPatreonManager patreonManager, ILogger logger)
        {
            string result;
            try { result = await patreonManager.SyncSupportersAsync(IsProduction); }
            catch (Exception exc) { result = "failed: " + exc.Message; logger?.LogError(exc, "Patreon supporters sync failed"); }
            patreonManager.LastSyncResult = result;
            patreonManager.LastSyncTime = DateTime.UtcNow;
            logger?.LogInformation("Patreon supporters sync: " + result);
            return result;
        }

        public void Dispose() => cts?.Dispose();
    }
}
