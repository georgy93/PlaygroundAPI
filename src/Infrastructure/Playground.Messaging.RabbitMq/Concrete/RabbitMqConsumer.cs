namespace Playground.Messaging.RabbitMq.Concrete;

using Abstract;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Generic;

internal sealed class RabbitMqConsumer : IRabbitMqConsumer, IAsyncDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqConsumer> _logger;

    // Not the publisher's connection: when the broker blocks publishers (resource alarm) it blocks their whole
    // connection, and consumers sharing it could no longer ack.
    private readonly DefaultRabbitMQPersistentConnection _connection;

    public RabbitMqConsumer(IOptions<RabbitMqSettings> options, ILoggerFactory loggerFactory)
    {
        _settings = options.Value;
        _logger = loggerFactory.CreateLogger<RabbitMqConsumer>();
        _connection = new DefaultRabbitMQPersistentConnection(
            _settings.ToConnectionFactory(connectionNameSuffix: ".consumer"),
            _settings.ConnectFailureCooldown,
            loggerFactory.CreateLogger<DefaultRabbitMQPersistentConnection>());
    }

    private string DeadLetterQueueName => $"{_settings.QueueName}.dead-letter";

    public async Task ConsumeAsync(IReadOnlyCollection<string> routingKeys, Func<RabbitMqMessage, CancellationToken, Task> handler, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (await _connection.TryConnectAsync(cancellationToken))
                    await ConsumeUntilConsumerLostAsync(routingKeys, handler, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Consuming queue {QueueName} failed. Retrying in {RetryDelay}.", _settings.QueueName, RetryDelay);
            }

            try
            {
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    private async Task ConsumeUntilConsumerLostAsync(IReadOnlyCollection<string> routingKeys, Func<RabbitMqMessage, CancellationToken, Task> handler, CancellationToken cancellationToken)
    {
        var channel = await _connection.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: false, publisherConfirmationTrackingEnabled: false), cancellationToken);

        try
        {
            await DeclareTopologyAsync(channel, routingKeys, cancellationToken);
            await channel.BasicQosAsync(prefetchSize: 0, _settings.PrefetchCount, global: false, cancellationToken);

            var consumerLost = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            // A lost connection is recovered by the client, together with this channel and consumer: nothing to do.
            // With the connection up, a closed channel (channel-level error) or a consumer cancelled by the broker
            // (e.g. queue deleted) is not recovered, so set everything up again.
            Task OnStopped(object sender, AsyncEventArgs args)
            {
                if (_connection.IsConnected)
                    consumerLost.TrySetResult();

                return Task.CompletedTask;
            }

            channel.ChannelShutdownAsync += OnStopped;

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(channel, delivery, handler, cancellationToken);
            consumer.UnregisteredAsync += OnStopped;

            await channel.BasicConsumeAsync(_settings.QueueName, autoAck: false, consumer, cancellationToken);

            _logger.LogInformation("Consuming queue {QueueName} for {RoutingKeys}.", _settings.QueueName, string.Join(", ", routingKeys));

            await consumerLost.Task.WaitAsync(cancellationToken);

            _logger.LogWarning("The consumer of queue {QueueName} stopped. Setting it up again.", _settings.QueueName);
        }
        finally
        {
            await CloseQuietlyAsync(channel);
        }
    }

    private async Task DeclareTopologyAsync(IChannel channel, IReadOnlyCollection<string> routingKeys, CancellationToken cancellationToken)
    {
        // Same arguments as the publisher's declaration, or the broker rejects it.
        await channel.ExchangeDeclareAsync(_settings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object> { ["x-queue-type"] = "quorum" },
            cancellationToken: cancellationToken);

        // Quorum queue: replicated, and counts deliveries itself, so a message that keeps failing is dead-lettered
        // after DeliveryLimit attempts instead of being redelivered forever.
        await channel.QueueDeclareAsync(_settings.QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object>
            {
                ["x-queue-type"] = "quorum",
                ["x-delivery-limit"] = _settings.DeliveryLimit,
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = DeadLetterQueueName
            },
            cancellationToken: cancellationToken);

        foreach (var routingKey in routingKeys)
            await channel.QueueBindAsync(_settings.QueueName, _settings.ExchangeName, routingKey, cancellationToken: cancellationToken);
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs delivery, Func<RabbitMqMessage, CancellationToken, Task> handler, CancellationToken cancellationToken)
    {
        var properties = delivery.BasicProperties;
        var message = new RabbitMqMessage(properties.MessageId, properties.Type ?? delivery.RoutingKey, delivery.RoutingKey, delivery.Body, delivery.Redelivered);

        try
        {
            await handler(message, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutting down: left unacked, the broker redelivers it once the channel closes.
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handling message {MessageId} ({MessageType}) failed. It is requeued, and dead-lettered to {DeadLetterQueue} after {DeliveryLimit} deliveries.",
                message.MessageId, message.Type, DeadLetterQueueName, _settings.DeliveryLimit);

            await TrySettleAsync(() => channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, CancellationToken.None), message);
            return;
        }

        await TrySettleAsync(() => channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, CancellationToken.None), message);
    }

    // If the channel is gone, the ack/nack can't be sent; the broker redelivers the message anyway.
    private async Task TrySettleAsync(Func<ValueTask> settle, RabbitMqMessage message)
    {
        try
        {
            await settle();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not acknowledge message {MessageId}; the broker will redeliver it.", message.MessageId);
        }
    }

    private async Task CloseQuietlyAsync(IChannel channel)
    {
        try
        {
            if (channel.IsOpen)
                await channel.CloseAsync();

            await channel.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Error while closing the RabbitMQ consumer channel.");
        }
    }
}
