namespace Playground.Application.DomainEventHandlers;

internal sealed class OrderStatusChangedDomainEventHandler(IOrderingIntegrationEventService orderingIntegrationEventService)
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
            order.BuyerId,
            notification.OrderStatus.Name,
            order.BuyerEmail,
            order.OrderDate,
            order.GetTotal(),
            items));
    }
}
