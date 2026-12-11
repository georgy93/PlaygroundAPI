namespace Playground.Infrastructure.HealthCheck;

public sealed record HealthCheck
{
    public string Status { get; init; }

    public string Component { get; init; }

    public string Description { get; init; }

    public TimeSpan Duration { get; init; }

    public string Error { get; init; }
}