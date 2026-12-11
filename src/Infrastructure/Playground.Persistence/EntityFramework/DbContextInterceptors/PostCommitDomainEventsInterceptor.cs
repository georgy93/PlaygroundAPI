namespace Playground.Persistence.EntityFramework.DbContextInterceptors;

using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

/// <summary>Holds the post-commit domain events of an explicit transaction until it commits; drops them if it doesn't.</summary>
internal sealed class PostCommitDomainEventsInterceptor : DbTransactionInterceptor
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
