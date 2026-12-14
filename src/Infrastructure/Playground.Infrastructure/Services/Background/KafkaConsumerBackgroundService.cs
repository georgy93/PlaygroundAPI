namespace Playground.Infrastructure.Services.Background;

using Confluent.Kafka;
using Domain.ValueObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Playground.Messaging.Kafka.Serialization.Json;

internal sealed class KafkaConsumerBackgroundService : BackgroundService
{
    private readonly ILogger<KafkaConsumerBackgroundService> _logger;
    private readonly string _topic;
    private readonly IConsumer<Null, Ping> _consumer;

    public KafkaConsumerBackgroundService(IConfiguration configuration, ILogger<KafkaConsumerBackgroundService> logger)
    {
        var consumerConfig = new ConsumerConfig
        {
            EnableAutoCommit = false,
            BootstrapServers = configuration.GetConnectionString("Kafka"),
            GroupId = $"PongConsumer-{Guid.NewGuid()}",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            FetchWaitMaxMs = 1,
            FetchErrorBackoffMs = 1, // retry immediately in case of fetch error
        };

        _consumer = new ConsumerBuilder<Null, Ping>(consumerConfig)
            .SetValueDeserializer(new JsonMessageDeserializer<Ping>())
            .Build();

        _logger = logger;
        _topic = "ping-pong";
    }

    public int MessagesConsumed { get; private set; }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.Run(() =>
    {
        using (_consumer)
        {
            _consumer.Subscribe(_topic);

            try
            {
                StartConsumerLoop(stoppingToken);
            }
            catch (OperationCanceledException ocex)
            {
                _logger.LogKafkaConsumerStopped(ocex);
            }
            finally
            {
                // Ensure the consumer leaves the group cleanly and final offsets are committed
                _consumer.Close();
            }
        }
    }, stoppingToken);

    private void StartConsumerLoop(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = _consumer.Consume(cancellationToken);
                if (consumeResult.IsPartitionEOF)
                    continue;

                MessagesConsumed++;

                HandleResult(consumeResult.Message.Value);
            }
            catch (ConsumeException consumeEx)
            {
                _logger.LogKafkaConsumeFailed(consumeEx, consumeEx.ConsumerRecord.Topic, consumeEx.Error.Reason);
            }
        }
    }

    private void HandleResult(Ping ping)
    {
        try
        {
            var delayMs = DateTimeOffset.UtcNow.Subtract(ping.CreatedAt).TotalMilliseconds;

            _logger.LogKafkaPong(ping.Id, delayMs);
        }
        catch (Exception ex)
        {
            _logger.LogKafkaPongFailed(ex);
        }
    }
}