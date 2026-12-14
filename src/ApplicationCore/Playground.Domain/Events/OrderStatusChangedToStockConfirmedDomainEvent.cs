namespace Playground.Domain.Events;

public sealed record OrderStatusChangedToStockConfirmedDomainEvent(Order Order) : INotification;
