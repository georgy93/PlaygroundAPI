namespace Playground.Persistence.EntityFramework.Services;

using Application.Common;
using Application.Common.Integration;
using Application.Services;
using EntityFramework;

/// <summary>
/// Transactional outbox: integration events are written to the IntegrationEventLog table in the same transaction as the
/// business data (opened by TransactionBehavior for every <see cref="ITransactionalCommand"/>), then published after the commit.
/// An event is therefore stored if and only if the business change is committed, and published at least once.
/// </summary>
internal sealed class OrderingIntegrationEventService(AppDbContext appDbContext, IIntegrationEventLogService integrationEventLogService, IIntegrationEventsService integrationEventsService)
    : IOrderingIntegrationEventService
{
    public Task AddAndSaveEventAsync(IntegrationEvent evt)
    {
        var transaction = appDbContext.GetCurrentTransaction()
            ?? throw new InvalidOperationException(
                $"{evt.GetType().Name} must be saved inside a transaction, so that it is committed together with the business changes. " +
                $"Raise it while handling a command marked with {nameof(ITransactionalCommand)}.");

        return integrationEventLogService.SaveEventAsync(evt, transaction);
    }

    public async Task PublishEventsThroughEventBusAsync(Guid transactionId, CancellationToken cancellationToken = default)
    {
        var pendingEvents = await integrationEventLogService.RetrieveEventLogsPendingToPublishAsync(transactionId, cancellationToken);

        foreach (var pendingEvent in pendingEvents)
            await integrationEventsService.PublishThroughEventBusAsync(pendingEvent.IntegrationEvent, cancellationToken);
    }
}
