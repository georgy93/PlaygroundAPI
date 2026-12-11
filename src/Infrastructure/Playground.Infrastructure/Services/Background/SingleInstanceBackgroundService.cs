namespace Playground.Infrastructure.Services.Background;

using Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Periodic background work that runs on only ONE instance at a time when several instances of the API are running.
/// <para>
/// Every <see cref="Period"/>, each instance tries to take the distributed lock <see cref="LockName"/> (without waiting).
/// The one that gets it runs <see cref="ExecuteOnceAsync"/> and releases the lock; the others skip that tick.
/// If the lock is lost mid-run, the cancellation token passed to <see cref="ExecuteOnceAsync"/> is cancelled.
/// </para>
/// <para>A failing run is logged and retried on the next tick; it never stops the service (or the host).</para>
/// </summary>
internal abstract class SingleInstanceBackgroundService(IServiceScopeFactory scopeFactory, ILogger logger) : BackgroundService
{
    /// <summary>Name of the distributed lock; must be the same on every instance and unique per kind of work.</summary>
    protected abstract string LockName { get; }

    protected abstract TimeSpan Period { get; }

    /// <summary>
    /// One run of the work, while holding the lock. <paramref name="services"/> is a fresh scope for this run.
    /// Honour <paramref name="cancellationToken"/>: it is cancelled on shutdown AND when the lock is lost.
    /// </summary>
    protected abstract Task ExecuteOnceAsync(IServiceProvider services, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield(); // don't hold up host startup

        using var timer = new PeriodicTimer(Period);

        try
        {
            do
            {
                await RunOnceIfLockAcquiredAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Clean shutdown.
        }
    }

    private async Task RunOnceIfLockAcquiredAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var distributedLock = scope.ServiceProvider.GetRequiredService<IDistributedLock>();

            await using var lockHandle = await distributedLock.TryAcquireAsync(LockName, stoppingToken);
            if (lockHandle is null)
            {
                logger.LogDebug("{Service}: lock {LockName} is held by another instance, skipping this run.", GetType().Name, LockName);

                return;
            }

            using var runCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, lockHandle.LockLost);

            try
            {
                await ExecuteOnceAsync(scope.ServiceProvider, runCancellation.Token);
            }
            catch (OperationCanceledException) when (lockHandle.LockLost.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("{Service}: lock {LockName} was lost during the run, which was stopped.", GetType().Name, LockName);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Service}: run failed, retrying on the next tick.", GetType().Name);
        }
    }
}
