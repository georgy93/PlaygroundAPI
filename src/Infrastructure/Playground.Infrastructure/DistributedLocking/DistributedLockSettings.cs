namespace Playground.Infrastructure.DistributedLocking;

public enum DistributedLockProvider
{
    /// <summary>sp_getapplock on the application database. No extra infrastructure; the default.</summary>
    SqlServer,

    /// <summary>SET NX with a lease on Redis. Takes load off the database; depends on Redis being available.</summary>
    Redis,

    /// <summary>pg_try_advisory_xact_lock on a PostgreSQL database.</summary>
    Postgres
}

public sealed record DistributedLockSettings
{
    public const string SectionName = "DistributedLock";

    public DistributedLockProvider Provider { get; init; } = DistributedLockProvider.SqlServer;

    /// <summary>
    /// SqlServer / Postgres: name of the connection string (in "ConnectionStrings") of the database that holds the locks.
    /// All instances must point at the same database.
    /// </summary>
    public string ConnectionStringName { get; init; } = "DefaultConnection";

    /// <summary>Prefixed to every lock name, so that several applications can share the same database / Redis.</summary>
    public string KeyPrefix { get; init; } = "playground";

    /// <summary>
    /// Redis only: how long the lock lives without being renewed. If the holder crashes without releasing it,
    /// the lock becomes free again after this. (SQL Server releases it as soon as the holder's connection dies.)
    /// </summary>
    public TimeSpan LeaseDuration { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How often a held lock is renewed (Redis) or verified (SQL Server). Must be well below <see cref="LeaseDuration"/>,
    /// so that a renewal can fail once and the holder still stops its work before the lease expires.
    /// </summary>
    public TimeSpan KeepAliveInterval { get; init; } = TimeSpan.FromSeconds(10);
}
