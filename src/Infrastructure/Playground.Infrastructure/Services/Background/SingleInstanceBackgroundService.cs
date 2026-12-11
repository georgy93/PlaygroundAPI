namespace Playground.Infrastructure.Services.Background;

using Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>Every <see cref="Period"/>, the instance that gets the lock runs the work; the others skip that tick.</summary>
internal abstract class SingleInstanceBackgroundService(IServiceScopeFactory scopeFactory, ILogger logger) : BackgroundService
{
    protected abstract string LockName { get; }

    protected abstract TimeSpan Period { get; }

    /// <summary><paramref name="cancellationToken"/> is also cancelled when the lock is lost.</summary>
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
