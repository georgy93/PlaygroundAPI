namespace Playground.Application.DomainEventHandlers;

using Common.Notifications;
using Interfaces;

internal sealed class NotifyBuyerWhenOrderChangedDomainEventHandler(IUserNotifier notifier, TimeProvider timeProvider)
    : INotificationHandler<OrderChangedDomainEvent>
{
    public Task Handle(OrderChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        var order = notification.Order;
        var payload = new OrderChangedNotification(order.Id, order.OrderStatus.Name, timeProvider.GetUtcNow().UtcDateTime);

        return notifier.NotifyAsync(order.BuyerEmail, OrderChangedNotification.Type, payload, cancellationToken);
    }
}
