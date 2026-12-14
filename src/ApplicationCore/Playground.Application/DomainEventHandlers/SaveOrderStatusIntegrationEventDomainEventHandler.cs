namespace Playground.Application.DomainEventHandlers;

internal sealed class SaveOrderStatusIntegrationEventDomainEventHandler(
    IBuyerRepository buyerRepository,
    IOrderingIntegrationEventService orderingIntegrationEventService,
    ILogger<SaveOrderStatusIntegrationEventDomainEventHandler> logger)
    : INotificationHandler<OrderStatusChangedToAwaitingValidationDomainEvent>,
      INotificationHandler<OrderStatusChangedToStockConfirmedDomainEvent>,
      INotificationHandler<OrderStatusChangedToPaidDomainEvent>,
      INotificationHandler<OrderShippedDomainEvent>,
      INotificationHandler<OrderCancelledDomainEvent>
{
    public Task Handle(OrderStatusChangedToAwaitingValidationDomainEvent notification, CancellationToken cancellationToken)
        => SaveAsync(notification.Order, OrderStatus.AwaitingValidation,
            new OrderStatusChangedToAwaitingValidationIntegrationEvent { OrderStockItems = GetStockItems(notification.Order) }, cancellationToken);

    public Task Handle(OrderStatusChangedToStockConfirmedDomainEvent notification, CancellationToken cancellationToken)
        => SaveAsync(notification.Order, OrderStatus.StockConfirmed, new OrderStatusChangedToStockConfirmedIntegrationEvent(), cancellationToken);

    public Task Handle(OrderStatusChangedToPaidDomainEvent notification, CancellationToken cancellationToken)
        => SaveAsync(notification.Order, OrderStatus.Paid,
            new OrderStatusChangedToPaidIntegrationEvent { OrderStockItems = GetStockItems(notification.Order) }, cancellationToken);

    public Task Handle(OrderShippedDomainEvent notification, CancellationToken cancellationToken)
        => SaveAsync(notification.Order, OrderStatus.Shipped, new OrderStatusChangedToShippedIntegrationEvent(), cancellationToken);

    public Task Handle(OrderCancelledDomainEvent notification, CancellationToken cancellationToken)
        => SaveAsync(notification.Order, OrderStatus.Cancelled, new OrderStatusChangedToCancelledIntegrationEvent(), cancellationToken);

    private async Task SaveAsync(Order order, OrderStatus status, OrderStatusChangedBaseIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        logger.LogOrderStatusUpdated(order.Id, status.Name);

        var buyer = await buyerRepository.LoadAsync(order.BuyerId, cancellationToken);

        await orderingIntegrationEventService.AddAndSaveEventAsync(integrationEvent with
        {
            OrderId = order.Id,
            OrderStatus = status.Name,
            BuyerName = buyer?.FullName.ToString()
        });
    }

    private static List<OrderStockItem> GetStockItems(Order order)
        => order.OrderItems.Select(item => new OrderStockItem(item.ProductId, item.Units)).ToList();
}
