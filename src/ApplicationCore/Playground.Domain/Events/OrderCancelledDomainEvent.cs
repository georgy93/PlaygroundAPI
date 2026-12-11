namespace Playground.Domain.Events;

public sealed record OrderCancelledDomainEvent(Order Order) : INotification;