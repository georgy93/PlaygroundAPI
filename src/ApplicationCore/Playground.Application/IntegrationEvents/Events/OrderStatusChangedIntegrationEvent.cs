namespace Playground.Application.IntegrationEvents.Events;

internal sealed record OrderStatusChangedIntegrationEvent(
    long OrderId,
    string OrderStatus,
    string BuyerEmail,
    DateTime OrderDate,
    decimal Total,
    IReadOnlyCollection<OrderStatusChangedIntegrationEvent.Item> Items) : IntegrationEvent
{
    internal sealed record Item(string ProductName, int Units, decimal UnitPrice);
}
