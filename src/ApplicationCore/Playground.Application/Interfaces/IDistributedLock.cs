namespace Playground.Application.Interfaces;

/// <summary>
/// A lock shared by all running instances of the application, so that only one of them does a piece of work at a time
/// (e.g. a background job). Implementations: SQL Server (sp_getapplock) or Redis, chosen by the "DistributedLock:Provider" setting.
/// </summary>
public interface IDistributedLock
{
    /// <summary>
    /// Tries once to acquire the lock, without waiting.
    /// Returns <see langword="null"/> if another instance holds it; otherwise a handle that releases the lock when disposed.
    /// </summary>
    Task<IDistributedLockHandle> TryAcquireAsync(string name, CancellationToken cancellationToken = default);
}

public interface IDistributedLockHandle : IAsyncDisposable
{
    string Name { get; }

    /// <summary>
    /// Cancelled if the lock is lost while held: Redis lease could not be renewed, or the SQL Server connection broke.
    /// Another instance may then acquire it, so the holder must stop its work: link this token into the work's cancellation.
    /// </summary>
    CancellationToken LockLost { get; }
}
