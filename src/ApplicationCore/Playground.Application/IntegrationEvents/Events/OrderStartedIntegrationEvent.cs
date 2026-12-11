namespace Playground.Application.IntegrationEvents.Events;

internal sealed record OrderStartedIntegrationEvent(long UserId) : IntegrationEvent;