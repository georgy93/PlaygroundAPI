namespace Playground.Domain.Events;

public sealed record OrderStatusChangedToStockConfirmedDomainEvent(int OrderId) : INotification;