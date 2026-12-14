namespace Playground.Application.DomainEventHandlers;

using Common.Caching;
using Common.Notifications;
using Interfaces;
using Microsoft.Extensions.Caching.Hybrid;

internal sealed class OrderChangedDomainEventHandler(
    HybridCache cache,
    IUserNotifier notifier,
    TimeProvider timeProvider,
    ILogger<OrderChangedDomainEventHandler> logger)
    : INotificationHandler<OrderChangedDomainEvent>
{
    public async Task Handle(OrderChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        var order = notification.Order;

        await EvictFromCacheAsync(notification, cancellationToken);
        await PushNotificationAsync(notification, cancellationToken);
    }

    private async Task EvictFromCacheAsync(OrderChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        await cache.RemoveAsync(OrderCacheKeys.ById(notification.Order.Id), cancellationToken);

        logger.LogOrderEvictedFromCache(notification.Order.Id);
    }

    private async Task PushNotificationAsync(OrderChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        var order = notification.Order;

        var payload = new OrderChangedNotification(order.Id, order.OrderStatus.Name, timeProvider.GetUtcNow().UtcDateTime);

        await notifier.NotifyAsync(order.BuyerEmail, OrderChangedNotification.Type, payload, cancellationToken);
    }
}