namespace Playground.Infrastructure.Services.Background;

using Application.Common.Integration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

/// <summary>
/// Re-publishes integration events whose publishing failed (outbox retry).
/// Single instance: otherwise every API instance would pick up the same failed events and publish them again.
/// </summary>
internal class IntegrationEventsPublisherBackgroundService(IServiceScopeFactory scopeFactory, ILogger<IntegrationEventsPublisherBackgroundService> logger)
    : SingleInstanceBackgroundService(scopeFactory, logger)
{
    protected override string LockName => "integration-events-publisher";

    protected override TimeSpan Period => TimeSpan.FromSeconds(3);

    protected override async Task ExecuteOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var integrationEventsPublisher = services.GetRequiredService<IIntegrationEventsService>();
        var integrationEventLogService = services.GetRequiredService<IIntegrationEventLogService>();

        var failedIntegrationEventLogEntries = await integrationEventLogService.RetrieveEventLogsFailedToPublishPublishAsync(cancellationToken);

        foreach (var integrationEventLogEntry in failedIntegrationEventLogEntries)
        {
            // Stop between events on shutdown or if the lock is lost (another instance may take over).
            cancellationToken.ThrowIfCancellationRequested();

            await integrationEventsPublisher.PublishThroughEventBusAsync(integrationEventLogEntry.IntegrationEvent);
        }
    }
}
