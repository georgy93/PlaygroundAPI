namespace Playground.Domain.SeedWork;

/// <summary>
/// Marks a domain event that must be dispatched only AFTER the unit of work has been committed.
/// <para>
/// Domain events that do not implement this interface are "in-transaction" events: they are dispatched
/// BEFORE SaveChanges, so their handlers' changes (made through the same scoped DbContext) are committed
/// atomically with the aggregate.
/// </para>
/// <para>
/// Post-commit events are for side effects outside the database (cache invalidation, notifications, ...)
/// that must not run if the transaction fails. The data is already committed when they run, so a failing
/// handler cannot roll it back: the failure is logged and the remaining post-commit events are still dispatched.
/// If the save or the transaction fails, post-commit events are discarded.
/// </para>
/// </summary>
public interface IPostCommitDomainEvent : INotification
{
}
