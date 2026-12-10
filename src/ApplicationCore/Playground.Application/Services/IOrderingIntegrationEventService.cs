namespace Playground.Application.Services;

public interface IOrderingIntegrationEventService
{
    Task PublishEventsThroughEventBusAsync(Guid transactionId);

    Task AddAndSaveEventAsync(IntegrationEvent evt);
}

public class OrderingIntegrationEventService :  IOrderingIntegrationEventService
{
    Task IOrderingIntegrationEventService.PublishEventsThroughEventBusAsync(Guid transactionId)
    {
        return Task.CompletedTask;
    }

    Task IOrderingIntegrationEventService.AddAndSaveEventAsync(IntegrationEvent evt)
    {
        return Task.CompletedTask;
    }
}