namespace Playground.Persistence.EntityFramework.Services;

using Application.Common.Integration;
using EntityFramework;
using System.Linq.Expressions;

internal class IntegrationEventLogService : IIntegrationEventLogService, IDisposable
{
    private readonly IntegrationEventLogDbContext _integrationEventLogContext;
    private readonly AppDbContext _appDbContext;

    private volatile bool _isDisposed;

    public IntegrationEventLogService(IntegrationEventLogDbContext integrationEventLogDbContext, AppDbContext appDbContext)
    {
        _integrationEventLogContext = integrationEventLogDbContext ?? throw new ArgumentNullException(nameof(integrationEventLogDbContext));
        _appDbContext = appDbContext;
    }

    public async Task<IEnumerable<IntegrationEventLogEntry>> RetrieveEventLogsPendingToPublishAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var tid = transactionId.ToString();

        return await RetrieveEventLogsBasedOnFilterAsync(e => e.TransactionId == tid && e.PublishState == EventState.NotPublished, cancellationToken);
    }

    public Task<IEnumerable<IntegrationEventLogEntry>> RetrieveEventLogsToRetryAsync(DateTime pendingCreatedBefore, int maxAttempts, int batchSize, CancellationToken cancellationToken)
    {
        return RetrieveEventLogsBasedOnFilterAsync(
            e => e.TimesSent < maxAttempts
                 && (e.PublishState == EventState.PublishedFailed
                     || ((e.PublishState == EventState.NotPublished || e.PublishState == EventState.InProgress) && e.CreationTime < pendingCreatedBefore)),
            cancellationToken,
            batchSize);
    }

    public async Task SaveEventAsync(IntegrationEvent integrationEvent, IDbContextTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var eventLogEntry = new IntegrationEventLogEntry(integrationEvent, transaction.TransactionId);
        var dbTransaction = transaction.GetDbTransaction();

        // The outbox entry must be committed in the SAME transaction as the business data. A transaction belongs to a
        // connection, so this context must use the business context's connection (both point at the same database).
        if (_integrationEventLogContext.Database.GetDbConnection() != dbTransaction.Connection)
            _integrationEventLogContext.Database.SetDbConnection(dbTransaction.Connection);

        await _integrationEventLogContext.Database.UseTransactionAsync(dbTransaction);

        try
        {
            _integrationEventLogContext.IntegrationEventEntries.Add(eventLogEntry);

            await _integrationEventLogContext.SaveChangesAsync();
        }
        finally
        {
            // Don't keep a reference to a transaction this context doesn't own: once it is committed, later queries
            // through this context (e.g. publishing after the commit) would fail with "transaction has completed".
            await _integrationEventLogContext.Database.UseTransactionAsync(null);
        }
    }

    public async Task SaveEventAndPlaygroundChangesAsync(IntegrationEvent integrationEvent)
    {
        // Use of an EF Core resiliency strategy when using multiple DbContexts within an explicit BeginTransaction():
        // See: https://docs.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency
        await ResilientTransaction.New(_appDbContext).ExecuteAsync(async () =>
        {
            // Achieving atomicity between original catalog database operation and the IntegrationEventLog thanks to a local transaction
            await _appDbContext.SaveChangesAsync(CancellationToken.None);
            await SaveEventAsync(integrationEvent, _appDbContext.Database.CurrentTransaction);
        });
    }

    public Task MarkEventAsPublishedAsync(Guid eventId) => UpdateEventStatusAsync(eventId, EventState.Published);

    public Task MarkEventAsInProgressAsync(Guid eventId) => UpdateEventStatusAsync(eventId, EventState.InProgress);

    public Task MarkEventAsFailedAsync(Guid eventId) => UpdateEventStatusAsync(eventId, EventState.PublishedFailed);

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_isDisposed)
            return;

        if (disposing)
            _integrationEventLogContext?.Dispose();

        _isDisposed = true;
    }

    private async Task<IEnumerable<IntegrationEventLogEntry>> RetrieveEventLogsBasedOnFilterAsync(Expression<Func<IntegrationEventLogEntry, bool>> filter, CancellationToken cancellationToken, int? take = null)
    {
        var query = _integrationEventLogContext.IntegrationEventEntries
           .Where(filter)
           .OrderBy(e => e.CreationTime); // publish in the order the events happened

        var result = await (take is null ? query : query.Take(take.Value)).ToListAsync(cancellationToken);

        return result.Select(e => e.DeserializeJsonContent());
    }

    private async Task UpdateEventStatusAsync(Guid eventId, EventState status)
    {
        var eventLogEntry = await _integrationEventLogContext.IntegrationEventEntries.SingleAsync(ie => ie.EventId == eventId);

        eventLogEntry.ChangePublishState(status);

        if (status == EventState.InProgress)
            eventLogEntry.IncreaseTimesSent();

        _integrationEventLogContext.IntegrationEventEntries.Update(eventLogEntry);

        await _integrationEventLogContext.SaveChangesAsync();
    }
}