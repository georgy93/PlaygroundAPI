namespace Playground.Infrastructure.DistributedLocking;

using Application.Interfaces;
using Microsoft.Extensions.Logging;

/// <summary>
/// A held lock, shared by the providers. While held, it calls <c>keepAliveAsync</c> every <c>keepAliveInterval</c>
/// (Redis: renew the lease; SQL Server: check the lock is still there). The first failure cancels <see cref="LockLost"/>:
/// we can no longer be sure we are the only holder, so the work must stop.
/// </summary>
internal sealed class DistributedLockHandle : IDistributedLockHandle
{
    private readonly Func<CancellationToken, Task<bool>> _keepAliveAsync;
    private readonly Func<ValueTask> _releaseAsync;
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _lockLost = new();
    private readonly CancellationTokenSource _stopKeepAlive = new();
    private readonly Task _keepAliveLoop;

    private int _disposed;

    public DistributedLockHandle(string name, Func<CancellationToken, Task<bool>> keepAliveAsync, TimeSpan keepAliveInterval, Func<ValueTask> releaseAsync, ILogger logger)
    {
        Name = name;
        _keepAliveAsync = keepAliveAsync;
        _releaseAsync = releaseAsync;
        _logger = logger;
        _keepAliveLoop = KeepAliveLoopAsync(keepAliveInterval);
    }

    public string Name { get; }

    public CancellationToken LockLost => _lockLost.Token;

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
            return;

        // Stop the keep-alive first: it may be using the same connection as the release.
        _stopKeepAlive.Cancel();
        await _keepAliveLoop;

        try
        {
            await _releaseAsync();
        }
        catch (Exception ex)
        {
            // Not fatal: SQL Server releases the lock when the connection closes, Redis when the lease expires.
            _logger.LogWarning(ex, "Failed to release distributed lock {LockName}. It will be freed when its connection closes / lease expires.", Name);
        }
        finally
        {
            _stopKeepAlive.Dispose();
            _lockLost.Dispose();
        }
    }

    // Never throws: DisposeAsync awaits it.
    private async Task KeepAliveLoopAsync(TimeSpan interval)
    {
        await Task.Yield(); // don't run the first part synchronously inside the constructor

        try
        {
            using var timer = new PeriodicTimer(interval);

            while (await timer.WaitForNextTickAsync(_stopKeepAlive.Token))
            {
                bool stillHeld;

                try
                {
                    stillHeld = await _keepAliveAsync(_stopKeepAlive.Token);
                }
                catch (OperationCanceledException) when (_stopKeepAlive.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Keep-alive of distributed lock {LockName} failed.", Name);
                    stillHeld = false;
                }

                if (!stillHeld)
                {
                    _logger.LogWarning("Distributed lock {LockName} was lost. Signalling the holder to stop.", Name);
                    await _lockLost.CancelAsync();

                    return;
                }
            }
        }
        catch (OperationCanceledException) when (_stopKeepAlive.IsCancellationRequested)
        {
            // Disposed: normal end.
        }
    }
}