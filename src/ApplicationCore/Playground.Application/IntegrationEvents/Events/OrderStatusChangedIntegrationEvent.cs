namespace Playground.Application.IntegrationEvents.Events;

public record OrderStatusChangedIntegrationEvent(
    int OrderId,
    string OrderStatus,
    string BuyerEmail,
    DateTime OrderDate,
    decimal Total,
    IReadOnlyCollection<OrderStatusChangedIntegrationEvent.Item> Items) : IntegrationEvent
{
    public record Item(string ProductName, int Units, decimal UnitPrice);
}
