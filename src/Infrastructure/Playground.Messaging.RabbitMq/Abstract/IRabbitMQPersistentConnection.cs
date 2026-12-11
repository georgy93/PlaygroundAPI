namespace Playground.Messaging.RabbitMq.Abstract;

public interface IRabbitMQPersistentConnection : IAsyncDisposable
{
    IConnection Connection { get; }

    bool IsConnected { get; }

    /// <summary>Broker resource alarm (memory/disk): publishes would hang until it clears.</summary>
    bool IsBlocked { get; }

    /// <summary>Doesn't throw: false while the broker is unreachable, in the cooldown after a failed attempt, or during recovery.</summary>
    Task<bool> TryConnectAsync(CancellationToken cancellationToken);

    Task<IChannel> CreateChannelAsync(CreateChannelOptions options, CancellationToken cancellationToken);
}
