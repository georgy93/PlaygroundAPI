namespace Playground.Messaging.RabbitMq.Abstract;

using System.Collections.Generic;

public interface IRabbitMqConsumer
{
    /// <summary>
    /// Acks a message when <paramref name="handler"/> completes and requeues it when it throws; the broker dead-letters it
    /// after DeliveryLimit retries. Reconnects and redeclares the queues and bindings by itself until cancelled.
    /// </summary>
    Task ConsumeAsync(IReadOnlyCollection<string> routingKeys, Func<RabbitMqMessage, CancellationToken, Task> handler, CancellationToken cancellationToken);
}

/// <summary><see cref="Body"/> is only valid until the handler returns.</summary>
public sealed record RabbitMqMessage(string MessageId, string Type, string RoutingKey, ReadOnlyMemory<byte> Body, bool Redelivered);
