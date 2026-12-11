namespace Playground.Messaging.RabbitMq.Abstract;

public interface IRabbitMqPublisher
{
    /// <summary>Completes once the broker has confirmed the message; throws if it nacks it, can't route it (mandatory) or can't be reached.</summary>
    Task PublishAsync(string routingKey, ReadOnlyMemory<byte> body, string messageId, string messageType, CancellationToken cancellationToken);
}
