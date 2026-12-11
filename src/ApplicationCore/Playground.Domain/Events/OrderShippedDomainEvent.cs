namespace Playground.Domain.Events;

public sealed record OrderShippedDomainEvent(Order Order) : INotification;