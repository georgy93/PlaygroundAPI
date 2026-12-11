namespace Playground.Persistence.EntityFramework.DbContextInterceptors;

using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

/// <summary>
/// When <see cref="AppDbContext.SaveEntitiesAsync"/> runs inside an explicit transaction (AppDbContext.BeginTransactionAsync,
/// ResilientTransaction, Database.BeginTransaction...), the post-commit domain events wait until that transaction ends:
/// dispatched after it commits, discarded if it fails or is rolled back.
/// </summary>
internal class PostCommitDomainEventsInterceptor : DbTransactionInterceptor
{
    public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is AppDbContext appDbContext)
            await appDbContext.DispatchPostCommitDomainEventsAsync();
    }

    // Sync commit: there is no async path to await on, so block on dispatch (no SynchronizationContext in ASP.NET Core).
    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        if (eventData.Context is AppDbContext appDbContext)
            appDbContext.DispatchPostCommitDomainEventsAsync().GetAwaiter().GetResult();
    }

    public override Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Discard(eventData);
        return Task.CompletedTask;
    }

    public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => Discard(eventData);

    public override Task TransactionFailedAsync(DbTransaction transaction, TransactionErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Discard(eventData);
        return Task.CompletedTask;
    }

    public override void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) => Discard(eventData);

    private static void Discard(DbContextEventData eventData)
    {
        if (eventData.Context is AppDbContext appDbContext)
            appDbContext.DiscardPostCommitDomainEvents();
    }
}
