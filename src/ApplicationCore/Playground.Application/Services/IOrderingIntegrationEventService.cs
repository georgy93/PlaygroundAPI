namespace Playground.Application.Services;

/// <summary>Transactional outbox for the integration events of the ordering domain.</summary>
public interface IOrderingIntegrationEventService
{
    /// <summary>
    /// Writes the event to the outbox in the CURRENT database transaction, so it is committed (or rolled back) together
    /// with the business changes. Must be called while handling an <see cref="Common.ITransactionalCommand"/>.
    /// </summary>
    Task AddAndSaveEventAsync(IntegrationEvent evt);

    /// <summary>Publishes the outbox events saved by the given (committed) transaction.</summary>
    Task PublishEventsThroughEventBusAsync(Guid transactionId, CancellationToken cancellationToken = default);
}
