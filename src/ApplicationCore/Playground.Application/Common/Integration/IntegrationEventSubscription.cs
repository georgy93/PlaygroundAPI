namespace Playground.Application.Common.Integration;

using Microsoft.Extensions.DependencyInjection;

/// <summary>An integration event type this application consumes. The message type / routing key is the event type's name.</summary>
public sealed record IntegrationEventSubscription(Type EventType)
{
    public string EventName => EventType.Name;
}

public static class IntegrationEventSubscriptionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddIntegrationEventHandler<TIntegrationEvent, THandler>()
            where TIntegrationEvent : IntegrationEvent
            where THandler : class, IIntegrationEventHandler<TIntegrationEvent>
            => services
                .AddScoped<IIntegrationEventHandler<TIntegrationEvent>, THandler>()
                .AddSingleton(new IntegrationEventSubscription(typeof(TIntegrationEvent)));
    }
}
