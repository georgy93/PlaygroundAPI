namespace Playground.Domain.Events;

public sealed record OrderStatusChangedToPaidDomainEvent(Order Order) : INotification;
