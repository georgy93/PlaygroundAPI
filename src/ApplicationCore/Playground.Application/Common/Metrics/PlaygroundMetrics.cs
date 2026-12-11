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

    public static readonly Histogram<double> RequestDuration = Meter.CreateHistogram(
        "playground.request.duration", unit: "s", description: "Duration of MediatR commands and queries.", tags: null, advice: DurationAdvice);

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
