namespace Playground.Application.Services;

public interface IOrderingIntegrationEventService
{
    /// <summary>Saves the event in the current transaction: call it while handling an <see cref="Common.ITransactionalCommand"/>.</summary>
    Task AddAndSaveEventAsync(IntegrationEvent evt);

    Task PublishEventsThroughEventBusAsync(Guid transactionId, CancellationToken cancellationToken = default);
}
