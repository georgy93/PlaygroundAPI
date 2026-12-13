namespace Playground.Infrastructure.RateLimiting;

internal sealed record RateLimitingSettings
{
    public const string SectionName = "RateLimiting";

    public RateLimitStore Store { get; init; } = RateLimitStore.Redis;

    public string KeyPrefix { get; init; } = "playground";

    /// <summary>Per client IP address, across every endpoint.</summary>
    public FixedWindowSettings GlobalPerIp { get; init; } = new();

    /// <summary>Per user, across the endpoints with the <see cref="RateLimitPolicies.OrdersRead"/> policy.</summary>
    public FixedWindowSettings OrdersRead { get; init; } = new();
}

internal sealed record FixedWindowSettings
{
    public int PermitLimit { get; init; }

    public TimeSpan Window { get; init; }

    public bool IsValid => PermitLimit > 0 && Window > TimeSpan.Zero;
}

internal enum RateLimitStore
{
    Redis,
    InMemory
}
