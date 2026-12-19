using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     Removes deleted characters for good once their hold (GameData.DeletedCharacterHold, 7 days) is over.
    /// </summary>
    /// <remarks>
    ///     An hour late harms nobody: the website stops offering the restore at the end of the hold anyway. The start
    ///     delay keeps the sweep out of the way while the data layer is still loading.
    /// </remarks>
    public class DeletedCharacterWatcher : IHostedService, IDisposable
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);
        private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(5);

        private readonly ILogger<DeletedCharacterWatcher> logger;
        private readonly PlayerManager players;

        private CancellationTokenSource cts;
        private Task worker;

        public DeletedCharacterWatcher(ILogger<DeletedCharacterWatcher> logger, PlayerManager players)
        {
            this.logger = logger;
            this.players = players;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            worker = Task.Run(() => RunAsync(cts.Token));
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            try
            {
                cts?.Cancel();
                if (worker != null) await worker;
            }
            catch (OperationCanceledException)
            {
                // expected on shutdown
            }
            catch (Exception exc)
            {
                logger.LogError("Deleted character watcher did not stop cleanly: " + exc);
            }
        }

        private async Task RunAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(StartDelay, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var removed = players.PurgeDeletedCharacters();
                    if (removed > 0) logger.LogInformation("Removed " + removed + " deleted characters for good, their 7 days were over.");
                }
                catch (Exception exc)
                {
                    // one bad sweep must not end the watcher; the next one tries again
                    logger.LogError("Removing deleted characters failed: " + exc);
                }

                try
                {
                    await Task.Delay(CheckInterval, token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        public void Dispose()
        {
            cts?.Dispose();
        }
    }
}
