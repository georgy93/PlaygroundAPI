namespace Playground.Domain.Events;

public record OrderStatusChangedDomainEvent(Order Order, OrderStatus OrderStatus) : INotification;
