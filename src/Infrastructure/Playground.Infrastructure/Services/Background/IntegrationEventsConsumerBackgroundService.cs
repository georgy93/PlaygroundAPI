namespace Playground.Infrastructure.Services.Background;

using Application.Common.Integration;
using Application.Common.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Playground.Messaging.RabbitMq.Abstract;
using System.Diagnostics;
using System.Text.Json;

/// <summary>Runs on every instance (competing consumers on one queue). Delivery is at-least-once: a handler can see an event twice.</summary>
internal sealed class IntegrationEventsConsumerBackgroundService(
    IRabbitMqConsumer consumer,
    IEnumerable<IntegrationEventSubscription> subscriptions,
    IServiceScopeFactory scopeFactory,
    ILogger<IntegrationEventsConsumerBackgroundService> logger) : BackgroundService
{
    private readonly Dictionary<string, Type> _eventTypes = subscriptions
        .DistinctBy(subscription => subscription.EventName)
        .ToDictionary(subscription => subscription.EventName, subscription => subscription.EventType);

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
        => _eventTypes.Count == 0
            ? Task.CompletedTask
            : consumer.ConsumeAsync(_eventTypes.Keys, HandleAsync, stoppingToken);

    private async Task HandleAsync(RabbitMqMessage message, CancellationToken cancellationToken)
    {
        var startTimestamp = Stopwatch.GetTimestamp();
        Exception error = null;

        try
        {
            await DispatchAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            error = ex;
            throw;
        }
        finally
        {
            var tags = PlaygroundMetrics.Outcome(error);
            tags.Add("event", message.Type ?? "unknown");

            PlaygroundMetrics.IntegrationEventHandleDuration.Record(Stopwatch.GetElapsedTime(startTimestamp).TotalSeconds, tags);
        }
    }

    private async Task DispatchAsync(RabbitMqMessage message, CancellationToken cancellationToken)
    {
        if (!_eventTypes.TryGetValue(message.Type, out var eventType))
            throw new InvalidOperationException($"No handler is registered for message type '{message.Type}'.");

        var integrationEvent = (IntegrationEvent)JsonSerializer.Deserialize(message.Body.Span, eventType)
            ?? throw new InvalidOperationException($"Message {message.MessageId} has an empty body.");

        await using var scope = scopeFactory.CreateAsyncScope();

        var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);

        foreach (IIntegrationEventHandler handler in scope.ServiceProvider.GetServices(handlerType))
            await handler.Handle(integrationEvent, cancellationToken);

        logger.LogDebug("Handled {EventType} {EventId}.", eventType.Name, integrationEvent.Id);
    }
}
