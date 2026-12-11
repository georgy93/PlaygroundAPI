namespace Playground.Messaging.RabbitMq.Abstract;

public interface IRabbitMqPublisher
{
    /// <summary>
    /// Publishes a persistent message to the integration events exchange and completes only once the broker has
    /// confirmed it (stored / routed). Throws if the broker rejects it, can't route it (mandatory), or can't be reached.
    /// </summary>
    /// <param name="routingKey">Routing key on the topic exchange (the event type name).</param>
    /// <param name="messageId">Unique id of the message, so that consumers can detect duplicates (at-least-once delivery).</param>
    /// <param name="messageType">Type name carried in the message properties.</param>
    Task PublishAsync(string routingKey, ReadOnlyMemory<byte> body, string messageId, string messageType, CancellationToken cancellationToken);
}
