namespace Playground.Infrastructure.DistributedLocking;

public enum DistributedLockProvider
{
    SqlServer,
    Redis,
    Postgres
}

internal sealed record DistributedLockSettings
{
    public const string SectionName = "DistributedLock";

    public DistributedLockProvider Provider { get; init; } = DistributedLockProvider.SqlServer;

    /// <summary>SqlServer / Postgres only.</summary>
    public string ConnectionStringName { get; init; } = "DefaultConnection";

    public string KeyPrefix { get; init; } = "playground";

    /// <summary>Redis only: how long the lock of a crashed holder stays taken.</summary>
    public TimeSpan LeaseDuration { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Must be well below <see cref="LeaseDuration"/>, so a failed renewal is noticed before the lease expires.</summary>
    public TimeSpan KeepAliveInterval { get; init; } = TimeSpan.FromSeconds(10);
}
