namespace Playground.Domain.Events;

// Carries the order, not its id: a new order has no id yet when the event is raised.
public record OrderChangedDomainEvent(Order Order) : IPostCommitDomainEvent;
