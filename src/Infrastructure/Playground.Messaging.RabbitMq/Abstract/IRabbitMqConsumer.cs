namespace Playground.Messaging.RabbitMq.Abstract;

using System.Collections.Generic;

public interface IRabbitMqConsumer
{
    Task ConsumeAsync(IReadOnlyCollection<string> routingKeys, Func<RabbitMqMessage, CancellationToken, Task> handler, CancellationToken cancellationToken);
}

/// <summary><see cref="Body"/> is only valid until the handler returns.</summary>
public sealed record RabbitMqMessage(string MessageId, string Type, string RoutingKey, ReadOnlyMemory<byte> Body, bool Redelivered);