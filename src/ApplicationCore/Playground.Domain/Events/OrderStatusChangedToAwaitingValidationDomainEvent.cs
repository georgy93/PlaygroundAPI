namespace Playground.Domain.Events;

public sealed record OrderStatusChangedToAwaitingValidationDomainEvent(Order Order) : INotification;
