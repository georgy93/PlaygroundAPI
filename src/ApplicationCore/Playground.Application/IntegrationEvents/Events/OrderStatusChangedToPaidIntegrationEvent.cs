namespace Playground.Application.IntegrationEvents.Events;

internal sealed record OrderStatusChangedToPaidIntegrationEvent : OrderStatusChangedBaseIntegrationEvent
{
    public IEnumerable<OrderStockItem> OrderStockItems { get; init; } = [];
}