namespace Playground.Infrastructure.Messaging.Integration;

using Application.Common.Integration;
using Application.Common.Metrics;
using Microsoft.Extensions.Logging;
using Playground.Messaging.RabbitMq.Abstract;
using System.Text.Json;

internal class IntegrationEventsService : IIntegrationEventsService
{
    private readonly ILogger<IntegrationEventsService> _logger;
    private readonly IIntegrationEventLogService _integrationEventLogService;
    private readonly IRabbitMqPublisher _publisher;

    private volatile bool _isDisposed;

    public IntegrationEventsService(ILogger<IntegrationEventsService> logger, IIntegrationEventLogService integrationEventLogService, IRabbitMqPublisher publisher)
    {
        _logger = logger;
        _integrationEventLogService = integrationEventLogService;
        _publisher = publisher;
    }

    public async Task PublishThroughEventBusAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var eventType = integrationEvent.GetType();

        try
        {
            // InProgress first: if the process dies mid-publish, the outbox job finds the event stuck InProgress and retries it.
            await _integrationEventLogService.MarkEventAsInProgressAsync(integrationEvent.Id);

            // Runtime type: with the static type (IntegrationEvent) only the base properties would be serialized.
            var body = JsonSerializer.SerializeToUtf8Bytes(integrationEvent, eventType);

            await _publisher.PublishAsync(
                routingKey: eventType.Name,
                body,
                messageId: integrationEvent.Id.ToString(),
                messageType: eventType.Name,
                cancellationToken);

            await _integrationEventLogService.MarkEventAsPublishedAsync(integrationEvent.Id);

            RecordPublished(eventType, error: null);

            _logger.LogInformation("Published integration event {EventId} ({EventType}).", integrationEvent.Id, eventType.Name);
        }
        catch (Exception ex)
        {
            RecordPublished(eventType, ex);

            _logger.LogError(ex, "Publishing integration event {EventId} ({EventType}) failed. The outbox job will retry it.", integrationEvent.Id, eventType.Name);

            await TryMarkEventAsFailedAsync(integrationEvent.Id);
        }
    }

    public Task SaveEventAndPlaygroundChangesAsync(IntegrationEvent integrationEvent) => _integrationEventLogService.SaveEventAndPlaygroundChangesAsync(integrationEvent);

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
    }

    // If even this fails (database down), the event stays InProgress/NotPublished and the outbox job picks it up as stale.
    private async Task TryMarkEventAsFailedAsync(Guid eventId)
    {
        try
        {
            await _integrationEventLogService.MarkEventAsFailedAsync(eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not mark integration event {EventId} as failed.", eventId);
        }
    }

    private static void RecordPublished(Type eventType, Exception error)
    {
        var tags = PlaygroundMetrics.Outcome(error);
        tags.Add("event", eventType.Name);

        PlaygroundMetrics.IntegrationEventsPublished.Add(1, tags);
    }
}
