namespace Playground.Messaging.RabbitMq.Abstract;

/// <summary>
/// The application's single RabbitMQ connection (one per process; channels are created from it as needed).
/// </summary>
public interface IRabbitMQPersistentConnection : IAsyncDisposable
{
    IConnection Connection { get; }

    bool IsConnected { get; }

    /// <summary>The broker is refusing publishes because of a resource alarm (memory/disk). Clears when it recovers.</summary>
    bool IsBlocked { get; }

    /// <summary>
    /// Connects if not connected yet. Returns false, without throwing, if the broker can't be reached, if a recent attempt
    /// failed (cooldown), or while the client is automatically recovering a lost connection.
    /// </summary>
    Task<bool> TryConnectAsync(CancellationToken cancellationToken);

    /// <summary>Creates a channel; connects first if needed. Throws if there is no open connection.</summary>
    Task<IChannel> CreateChannelAsync(CreateChannelOptions options, CancellationToken cancellationToken);
}
