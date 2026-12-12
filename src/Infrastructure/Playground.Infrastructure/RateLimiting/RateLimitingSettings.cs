namespace Playground.Infrastructure.RateLimiting;

internal sealed record RateLimitingSettings
{
    public const string SectionName = "RateLimiting";

    public RateLimitStore Store { get; init; } = RateLimitStore.Redis;

    public string KeyPrefix { get; init; } = "playground";

    public FixedWindowSettings OrdersRead { get; init; } = new();
}

internal sealed record FixedWindowSettings
{
    public int PermitLimit { get; init; } = 100;

    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(1);
}

internal enum RateLimitStore
{
    Redis,
    InMemory
}
