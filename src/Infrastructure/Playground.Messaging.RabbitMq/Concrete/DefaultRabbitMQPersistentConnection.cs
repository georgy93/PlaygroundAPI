namespace Playground.Messaging.RabbitMq.Concrete;

using Abstract;
using Microsoft.Extensions.Logging;

/// <summary>
/// Creates the connection once, on first use. After that, connection loss is handled by the client's automatic recovery
/// (see <see cref="Extensions"/>): this class never opens a second connection, it only reports state.
/// </summary>
internal sealed class DefaultRabbitMQPersistentConnection : IRabbitMQPersistentConnection
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly TimeSpan _connectFailureCooldown;
    private readonly ILogger<DefaultRabbitMQPersistentConnection> _logger;
    private readonly SemaphoreSlim _connectLock = new(1, 1);

    private IConnection _connection;
    private DateTime _nextConnectAttemptUtc = DateTime.MinValue;
    private volatile bool _isBlocked;
    private volatile bool _disposed;

    public DefaultRabbitMQPersistentConnection(IConnectionFactory connectionFactory, TimeSpan connectFailureCooldown, ILogger<DefaultRabbitMQPersistentConnection> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _connectFailureCooldown = connectFailureCooldown;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IConnection Connection => _connection;

    public bool IsConnected => !_disposed && _connection is { IsOpen: true };

    public bool IsBlocked => _isBlocked;

    public async Task<bool> TryConnectAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (IsConnected)
            return true;

        await _connectLock.WaitAsync(cancellationToken);

        try
        {
            if (IsConnected)
                return true;

            // Created before but not open: the client is recovering it. Wait for that, don't create another one.
            if (_connection is not null)
                return false;

            if (DateTime.UtcNow < _nextConnectAttemptUtc)
                return false;

            _logger.LogInformation("RabbitMQ client is connecting.");

            try
            {
                var connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);

                connection.ConnectionShutdownAsync += OnConnectionShutdownAsync;
                connection.RecoverySucceededAsync += OnRecoverySucceededAsync;
                connection.ConnectionRecoveryErrorAsync += OnConnectionRecoveryErrorAsync;
                connection.ConnectionBlockedAsync += OnConnectionBlockedAsync;
                connection.ConnectionUnblockedAsync += OnConnectionUnblockedAsync;
                connection.CallbackExceptionAsync += OnCallbackExceptionAsync;

                _connection = connection;

                _logger.LogInformation("RabbitMQ client connected to {HostName}.", connection.Endpoint.HostName);

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _nextConnectAttemptUtc = DateTime.UtcNow + _connectFailureCooldown;

                _logger.LogWarning(ex, "RabbitMQ client could not connect. Next attempt in {Cooldown}.", _connectFailureCooldown);

                return false;
            }
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async Task<IChannel> CreateChannelAsync(CreateChannelOptions options, CancellationToken cancellationToken)
    {
        if (!await TryConnectAsync(cancellationToken))
            throw new InvalidOperationException("No RabbitMQ connection is available.");

        return await _connection.CreateChannelAsync(options, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        // First, so that the shutdown event raised by closing the connection is recognised as ours.
        _disposed = true;

        try
        {
            if (_connection is not null)
            {
                await _connection.CloseAsync();
                await _connection.DisposeAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while closing the RabbitMQ connection.");
        }
        finally
        {
            _connectLock.Dispose();
        }
    }

    private Task OnConnectionShutdownAsync(object sender, ShutdownEventArgs reason)
    {
        if (!_disposed)
            _logger.LogWarning("RabbitMQ connection lost ({Initiator}: {ReplyText}). The client will recover it automatically.", reason.Initiator, reason.ReplyText);

        return Task.CompletedTask;
    }

    private Task OnRecoverySucceededAsync(object sender, AsyncEventArgs e)
    {
        _logger.LogInformation("RabbitMQ connection recovered.");

        return Task.CompletedTask;
    }

    private Task OnConnectionRecoveryErrorAsync(object sender, ConnectionRecoveryErrorEventArgs e)
    {
        _logger.LogWarning(e.Exception, "RabbitMQ connection recovery attempt failed. Retrying.");

        return Task.CompletedTask;
    }

    // Resource alarm on the broker (memory/disk): publishes would hang. Not a connection problem: don't reconnect, stop publishing.
    private Task OnConnectionBlockedAsync(object sender, ConnectionBlockedEventArgs e)
    {
        _isBlocked = true;
        _logger.LogWarning("RabbitMQ broker is blocking publishers: {Reason}.", e.Reason);

        return Task.CompletedTask;
    }

    private Task OnConnectionUnblockedAsync(object sender, AsyncEventArgs e)
    {
        _isBlocked = false;
        _logger.LogInformation("RabbitMQ broker is accepting publishes again.");

        return Task.CompletedTask;
    }

    // An exception thrown by one of OUR callbacks (e.g. a consumer handler). Not a connection problem: log it.
    private Task OnCallbackExceptionAsync(object sender, CallbackExceptionEventArgs e)
    {
        _logger.LogError(e.Exception, "Exception in a RabbitMQ callback.");

        return Task.CompletedTask;
    }
}
