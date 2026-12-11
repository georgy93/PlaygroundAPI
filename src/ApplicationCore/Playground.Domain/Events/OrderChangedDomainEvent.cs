namespace Playground.Domain.Events;

/// <summary>
/// Raised when the state of an order visible to readers changes. Dispatched after commit.
/// Carries the aggregate rather than its id, so that the id is available even for a new order (assigned on save).
/// </summary>
public record OrderChangedDomainEvent(Order Order) : IPostCommitDomainEvent;
