namespace Playground.Application.DomainEventHandlers;

using Common.Caching;
using Microsoft.Extensions.Caching.Hybrid;

/// <summary>
/// Post-commit: evicts the cached order once the change is persisted, so the next read reloads it from the DB.
/// Removal goes to L1 + L2 (Redis), and the FusionCache backplane evicts the L1 copy on the other instances.
/// </summary>
internal class OrderChangedDomainEventHandler : INotificationHandler<OrderChangedDomainEvent>
{
    private readonly HybridCache _cache;
    private readonly ILogger<OrderChangedDomainEventHandler> _logger;

    public OrderChangedDomainEventHandler(HybridCache cache, ILogger<OrderChangedDomainEventHandler> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task Handle(OrderChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        var orderId = notification.Order.Id;

        await _cache.RemoveAsync(OrderCacheKeys.ById(orderId), cancellationToken);

        _logger.LogDebug("Evicted order {OrderId} from cache.", orderId);
    }
}
