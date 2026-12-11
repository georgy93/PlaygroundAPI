namespace Playground.Domain.SeedWork;

/// <summary>
/// Dispatched after the transaction commits (discarded if it fails), for side effects outside the database.
/// Other domain events are dispatched before SaveChanges, inside the transaction.
/// </summary>
public interface IPostCommitDomainEvent : INotification
{
}
