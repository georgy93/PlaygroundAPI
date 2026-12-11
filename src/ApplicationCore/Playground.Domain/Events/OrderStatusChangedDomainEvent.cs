namespace Playground.Domain.Events;

public sealed record OrderStatusChangedDomainEvent(Order Order, OrderStatus OrderStatus) : INotification;
