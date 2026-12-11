namespace Playground.Application.Common.Integration;

public interface IIntegrationEventsService : IDisposable
{
    Task PublishThroughEventBusAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken = default);

    Task SaveEventAndPlaygroundChangesAsync(IntegrationEvent integrationEvent);
}