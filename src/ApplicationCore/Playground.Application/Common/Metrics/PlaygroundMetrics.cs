namespace Playground.Application.Common.Metrics;

using System.Diagnostics;
using System.Diagnostics.Metrics;

public static class PlaygroundMetrics
{
    public const string MeterName = "Playground";

    private static readonly Meter Meter = new(MeterName);

    private static readonly InstrumentAdvice<double> DurationAdvice = new()
    {
        HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10]
    };

    // Redis usually answers in well under a millisecond, below the first bucket of DurationAdvice.
    private static readonly InstrumentAdvice<double> FastDurationAdvice = new()
    {
        HistogramBucketBoundaries = [0.0001, 0.00025, 0.0005, 0.001, 0.0025, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5]
    };

    public static readonly Histogram<double> RequestDuration = Meter.CreateHistogram(
        "playground.request.duration", unit: "s", description: "Duration of MediatR commands and queries.", tags: null, advice: DurationAdvice);

    public static readonly Histogram<double> RedisCommandDuration = Meter.CreateHistogram(
        "db.client.operation.duration", unit: "s", description: "Duration of Redis commands, from creation to completion.", tags: null, advice: FastDurationAdvice);

    public static readonly Counter<long> CacheReads = Meter.CreateCounter<long>(
        "playground.cache.reads", unit: "{read}", description: "Cache reads by result: l1_hit (memory), l2_hit (Redis) or miss.");

    public static readonly Histogram<double> OutgoingRequestDuration = Meter.CreateHistogram(
        "playground.http.client.request.duration", unit: "s", description: "Duration of outgoing HTTP requests as their caller sees them, retries included.", tags: null, advice: DurationAdvice);

    public static readonly Counter<long> IntegrationEventsPublished = Meter.CreateCounter<long>(
        "playground.integration_events.published", unit: "{event}", description: "Integration events published to the message broker.");

    public static readonly Histogram<double> IntegrationEventHandleDuration = Meter.CreateHistogram(
        "playground.integration_events.handle.duration", unit: "s", description: "Duration of handling a consumed integration event.", tags: null, advice: DurationAdvice);

    public static readonly Counter<long> EmailsSent = Meter.CreateCounter<long>(
        "playground.emails.sent", unit: "{email}", description: "Emails sent.");

    public static TagList Outcome(Exception error)
    {
        var tags = new TagList { { "outcome", error is null ? "success" : "failure" } };

        if (error is not null)
            tags.Add("error.type", error.GetType().Name);

        return tags;
    }
}
