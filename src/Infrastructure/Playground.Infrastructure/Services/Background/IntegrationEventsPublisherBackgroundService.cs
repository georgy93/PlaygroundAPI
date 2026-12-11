namespace Playground.Infrastructure.Services.Background;

using Application.Common.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Playground.Messaging.RabbitMq.Abstract;

/// <summary>
/// Outbox relay: (re)publishes integration events that weren't published right after their commit.
/// <list type="bullet">
/// <item>PublishedFailed: publishing failed (broker down, message unroutable...).</item>
/// <item>NotPublished / InProgress older than <see cref="PendingGracePeriod"/>: the publish after commit never ran or the process died mid-publish.</item>
/// </list>
/// After <see cref="MaxPublishAttempts"/> attempts an event is left as PublishedFailed for someone to look at.
/// Runs are skipped while RabbitMQ is unreachable, so an outage doesn't use up attempts.
/// Single instance: otherwise every API instance would publish the same events.
/// </summary>
internal class IntegrationEventsPublisherBackgroundService(IServiceScopeFactory scopeFactory, ILogger<IntegrationEventsPublisherBackgroundService> logger)
    : SingleInstanceBackgroundService(scopeFactory, logger)
{
    private const int MaxPublishAttempts = 10;
    private const int BatchSize = 100;

    // Leaves time for the request that committed an event to publish it itself, so both don't publish it.
    private static readonly TimeSpan PendingGracePeriod = TimeSpan.FromMinutes(1);

    protected override string LockName => "integration-events-publisher";

    protected override TimeSpan Period => TimeSpan.FromSeconds(3);

    protected override async Task ExecuteOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        // Every publish attempt counts towards MaxPublishAttempts, so don't attempt while the broker is unreachable or blocked:
        // otherwise an outage longer than MaxPublishAttempts * Period would make the outbox give up on every pending event.
        var rabbitMqConnection = services.GetRequiredService<IRabbitMQPersistentConnection>();

        if (!await rabbitMqConnection.TryConnectAsync(cancellationToken) || rabbitMqConnection.IsBlocked)
        {
            logger.LogDebug("RabbitMQ is unavailable; outbox relay skipped this run.");
            return;
        }

        var integrationEventsPublisher = services.GetRequiredService<IIntegrationEventsService>();
        var integrationEventLogService = services.GetRequiredService<IIntegrationEventLogService>();

        var eventsToPublish = await integrationEventLogService.RetrieveEventLogsToRetryAsync(
            pendingCreatedBefore: DateTime.UtcNow - PendingGracePeriod,
            MaxPublishAttempts,
            BatchSize,
            cancellationToken);

        foreach (var integrationEventLogEntry in eventsToPublish)
        {
            // Stop between events on shutdown or if the lock is lost (another instance may take over).
            cancellationToken.ThrowIfCancellationRequested();

            await integrationEventsPublisher.PublishThroughEventBusAsync(integrationEventLogEntry.IntegrationEvent, cancellationToken);
        }
    }
}
