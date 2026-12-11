namespace Playground.Application.IntegrationEvents.Events;

internal sealed record OrderStatusChangedToAwaitingValidationIntegrationEvent : OrderStatusChangedBaseIntegrationEvent
{
    public IEnumerable<OrderStockItem> OrderStockItems { get; init; } = [];
}

internal sealed record OrderStockItem(int ProductId, int Units);