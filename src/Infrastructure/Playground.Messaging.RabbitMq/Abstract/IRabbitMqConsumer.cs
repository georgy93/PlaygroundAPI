namespace Playground.Messaging.RabbitMq.Abstract;

using System.Collections.Generic;

public interface IRabbitMqConsumer
{
    /// <summary>
    /// Consumes the application's queue until cancelled, (re)connecting and declaring the queue, its dead-letter queue and
    /// one binding per routing key as needed. A message is acked when <paramref name="handler"/> completes; when it throws,
    /// the message is requeued, and dead-lettered once it has been retried DeliveryLimit times.
    /// </summary>
    Task ConsumeAsync(IReadOnlyCollection<string> routingKeys, Func<RabbitMqMessage, CancellationToken, Task> handler, CancellationToken cancellationToken);
}

/// <summary><see cref="Body"/> is only valid until the handler returns.</summary>
public sealed record RabbitMqMessage(string MessageId, string Type, string RoutingKey, ReadOnlyMemory<byte> Body, bool Redelivered);
