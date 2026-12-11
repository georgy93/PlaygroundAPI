namespace Playground.Messaging.RabbitMq.Concrete;

using Abstract;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Mime;

/// <summary>One long-lived channel with publisher confirms; publishes are serialised because a channel must not be shared between threads.</summary>
internal sealed class RabbitMqPublisher(IRabbitMQPersistentConnection connection, IOptions<RabbitMqSettings> options, ILogger<RabbitMqPublisher> logger)
    : IRabbitMqPublisher, IAsyncDisposable
{
    private readonly SemaphoreSlim _channelLock = new(1, 1);

    private IChannel _channel;

    public async Task PublishAsync(string routingKey, ReadOnlyMemory<byte> body, string messageId, string messageType, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await PublishOnceAsync(settings, routingKey, body, messageId, messageType, cancellationToken);

                return;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt <= settings.PublishRetryCount)
            {
                logger.LogWarning(ex, "Publishing message {MessageId} was interrupted (attempt {Attempt}). Retrying.", messageId, attempt);

                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            try
            {
                await _channel.CloseAsync();
                await _channel.DisposeAsync();
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Error while closing the RabbitMQ publishing channel.");
            }
        }

        _channelLock.Dispose();
    }

    private async Task PublishOnceAsync(RabbitMqSettings settings, string routingKey, ReadOnlyMemory<byte> body, string messageId, string messageType, CancellationToken cancellationToken)
    {
        if (connection.IsBlocked)
            throw new InvalidOperationException("The RabbitMQ broker is blocking publishers (resource alarm).");

        await _channelLock.WaitAsync(cancellationToken);

        try
        {
            var channel = await GetOrCreateChannelAsync(settings, cancellationToken);

            var properties = new BasicProperties
            {
                MessageId = messageId,
                Type = messageType,
                ContentType = MediaTypeNames.Application.Json,
                DeliveryMode = DeliveryModes.Persistent,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            await channel.BasicPublishAsync(settings.ExchangeName, routingKey, settings.MandatoryPublish, properties, body, cancellationToken);
        }
        finally
        {
            _channelLock.Release();
        }
    }

    private async Task<IChannel> GetOrCreateChannelAsync(RabbitMqSettings settings, CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        // Closed by the broker after a channel-level error (not recovered automatically): replace it.
        if (_channel is not null)
        {
            try
            {
                await _channel.DisposeAsync();
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Error while disposing a closed RabbitMQ channel.");
            }

            _channel = null;
        }

        var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        await channel.ExchangeDeclareAsync(settings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        _channel = channel;

        return channel;
    }

    // Interrupted by a connection/channel problem (e.g. during recovery): worth an immediate retry. Anything else is left to the outbox.
    private static bool IsTransient(Exception ex) => ex is AlreadyClosedException or OperationInterruptedException;
}
