namespace Playground.Persistence.EntityFramework.Extensions;

using Domain.SeedWork;
using MediatR;

internal static class DbContextExtensions
{
    // Guards against handlers that keep raising new events forever.
    private const int MaxInTransactionDispatchRounds = 10;

    /// <summary>
    /// Dispatches in-transaction domain events (those NOT marked with <see cref="IPostCommitDomainEvent"/>) before SaveChanges.
    /// Handlers may raise further events on tracked entities, so dispatching repeats until none are left.
    /// </summary>
    public static async Task DispatchInTransactionDomainEventsAsync(this DbContext context, IMediator mediator, CancellationToken cancellationToken)
    {
        for (var round = 1; ; round++)
        {
            var domainEvents = context.TakeDomainEvents(domainEvent => domainEvent is not IPostCommitDomainEvent);
            if (domainEvents.Count == 0)
                return;

            if (round > MaxInTransactionDispatchRounds)
                throw new InvalidOperationException($"In-transaction domain events were still being raised after {MaxInTransactionDispatchRounds} dispatch rounds.");

            foreach (var domainEvent in domainEvents)
                await mediator.Publish(domainEvent, cancellationToken);
        }
    }

    /// <summary>
    /// Removes and returns the post-commit domain events of all tracked entities. They are dispatched once the data is committed.
    /// </summary>
    public static List<INotification> TakePostCommitDomainEvents(this DbContext context)
        => context.TakeDomainEvents(domainEvent => domainEvent is IPostCommitDomainEvent);

    private static List<INotification> TakeDomainEvents(this DbContext context, Func<INotification, bool> predicate)
    {
        var taken = new List<INotification>();

        var entities = context.ChangeTracker
            .Entries<IDomainEntity>()
            .Select(entry => entry.Entity)
            .ToList();

        foreach (var entity in entities)
        {
            foreach (var domainEvent in entity.DomainEvents.Where(predicate).ToList())
            {
                entity.RemoveDomainEvent(domainEvent);
                taken.Add(domainEvent);
            }
        }

        return taken;
    }
}
