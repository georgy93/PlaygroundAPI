namespace Playground.Domain.Events;

public sealed record OrderStatusChangedToAwaitingValidationDomainEvent(int OrderId, IEnumerable<OrderItem> OrderItems) : INotification;