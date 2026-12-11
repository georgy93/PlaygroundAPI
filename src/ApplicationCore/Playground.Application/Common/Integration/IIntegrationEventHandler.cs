namespace Playground.Application.Common.Integration;

public interface IIntegrationEventHandler
{
    Task Handle(IntegrationEvent integrationEvent, CancellationToken cancellationToken);
}

public interface IIntegrationEventHandler<in TIntegrationEvent> : IIntegrationEventHandler
    where TIntegrationEvent : IntegrationEvent
{
    Task Handle(TIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    Task IIntegrationEventHandler.Handle(IntegrationEvent integrationEvent, CancellationToken cancellationToken)
        => Handle((TIntegrationEvent)integrationEvent, cancellationToken);
}
