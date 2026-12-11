namespace Playground.Infrastructure.Services.Background;

using Application.Common.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Playground.Messaging.RabbitMq.Abstract;

/// <summary>Outbox relay: retries the integration events that weren't published right after their commit.</summary>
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
        // Publish attempts are limited, so a broker outage must not use them up.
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
            cancellationToken.ThrowIfCancellationRequested();

            await integrationEventsPublisher.PublishThroughEventBusAsync(integrationEventLogEntry.IntegrationEvent, cancellationToken);
        }
    }
}
