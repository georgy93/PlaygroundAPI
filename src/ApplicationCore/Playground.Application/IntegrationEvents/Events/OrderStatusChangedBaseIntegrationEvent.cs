namespace Playground.Application.IntegrationEvents.Events;

internal closed record OrderStatusChangedBaseIntegrationEvent : IntegrationEvent
{
    public long OrderId { get; init; }

    public string OrderStatus { get; init; }

    public string BuyerName { get; init; }
}