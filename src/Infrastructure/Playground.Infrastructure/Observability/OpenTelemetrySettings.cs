namespace Playground.Infrastructure.Observability;

internal sealed record OpenTelemetrySettings
{
    public string ServiceName { get; init; } = "playground-api";

    /// <summary>Metrics are only exported when set.</summary>
    public Uri OtlpMetricsEndpoint { get; init; }

    public TimeSpan MetricsExportInterval { get; init; } = TimeSpan.FromSeconds(10);
}
