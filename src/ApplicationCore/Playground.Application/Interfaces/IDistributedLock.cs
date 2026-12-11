namespace Playground.Application.Interfaces;

public interface IDistributedLock
{
    /// <summary>Doesn't wait: <see langword="null"/> if another instance holds the lock.</summary>
    Task<IDistributedLockHandle> TryAcquireAsync(string name, CancellationToken cancellationToken = default);
}

public interface IDistributedLockHandle : IAsyncDisposable
{
    string Name { get; }

    /// <summary>Cancelled if the lock is lost while held: another instance may take it, so the work must stop.</summary>
    CancellationToken LockLost { get; }
}
