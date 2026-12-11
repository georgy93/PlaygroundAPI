namespace Playground.Application.DomainEventHandlers;

// In-transaction: the integration event is written to the outbox in the same transaction as the status change.
internal class OrderStatusChangedDomainEventHandler(IOrderingIntegrationEventService orderingIntegrationEventService)
    : INotificationHandler<OrderStatusChangedDomainEvent>
{
    public async Task Handle(OrderStatusChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        var order = notification.Order;

        var items = order.OrderItems
            .Select(item => new OrderStatusChangedIntegrationEvent.Item(item.ProductName, item.Units, item.UnitPrice))
            .ToList();

        await orderingIntegrationEventService.AddAndSaveEventAsync(new OrderStatusChangedIntegrationEvent(
            order.Id,
            notification.OrderStatus.Name,
            order.BuyerEmail,
            order.OrderDate,
            order.GetTotal(),
            items));
    }
}
