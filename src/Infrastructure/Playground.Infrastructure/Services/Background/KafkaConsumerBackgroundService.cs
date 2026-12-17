namespace Playground.Infrastructure.Services.Background;

using Confluent.Kafka;
using Domain.ValueObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Playground.Messaging.Kafka.Serialization.Json;
using StackExchange.Redis;

internal sealed class KafkaConsumerBackgroundService : BackgroundService
{
    private const string ProcessedKeyPrefix = "playground:kafka-processed:";
    private static readonly TimeSpan DeduplicationWindow = TimeSpan.FromMinutes(10);

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<KafkaConsumerBackgroundService> _logger;
    private readonly string _topic;
    private readonly string _groupId;
    private readonly IConsumer<Null, Ping> _consumer;

    public KafkaConsumerBackgroundService(IConfiguration configuration, IConnectionMultiplexer redis, ILogger<KafkaConsumerBackgroundService> logger)
    {
        _groupId = configuration["Kafka:ConsumerGroupId"] ?? throw new InvalidOperationException("Kafka:ConsumerGroupId is missing.");

        var consumerConfig = new ConsumerConfig
        {
            EnableAutoCommit = false,
            BootstrapServers = configuration.GetConnectionString("Kafka"),
            GroupId = _groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            FetchWaitMaxMs = 1,
            FetchErrorBackoffMs = 1, // retry immediately in case of fetch error
        };

        _consumer = new ConsumerBuilder<Null, Ping>(consumerConfig)
            .SetValueDeserializer(new JsonMessageDeserializer<Ping>())
            .Build();

        _redis = redis;
        _logger = logger;
        _topic = "ping-pong";
    }

    public int MessagesConsumed { get; private set; }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.Run(async () =>
    {
        using (_consumer)
        {
            _consumer.Subscribe(_topic);

            try
            {
                await StartConsumerLoopAsync(stoppingToken);
            }
            catch (OperationCanceledException ocex)
            {
                _logger.LogKafkaConsumerStopped(ocex);
            }
            finally
            {
                // Leaves the group at once, so its partitions are reassigned without waiting for the session timeout.
                _consumer.Close();
            }
        }
    }, stoppingToken);

    private async Task StartConsumerLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // Blocks this thread (hence Task.Run) until a message arrives, checking the token every 100 ms (CancellationDelayMaxMs).
                // While Kafka is unreachable it keeps waiting and reconnecting instead of throwing.
                var consumeResult = _consumer.Consume(cancellationToken);

                // Never true while EnablePartitionEof is off (the default); kept so turning it on can't hand a message-less result to the handler.
                if (consumeResult.IsPartitionEOF)
                    continue;

                MessagesConsumed++;

                var ping = consumeResult.Message.Value;

                if (await IsDuplicateAsync(ping.Id))
                    _logger.LogKafkaDuplicateSkipped(ping.Id);
                else
                    HandleResult(ping);

                Commit(consumeResult);
            }
            catch (ConsumeException consumeEx)
            {
                _logger.LogKafkaConsumeFailed(consumeEx, consumeEx.ConsumerRecord.Topic, consumeEx.Error.Reason);
            }
        }
    }

    // Checks and records the ping in one atomic SET NX, so within the window only its first delivery counts as new,
    // even when two instances receive it at once (e.g. during a rebalance).
    private async Task<bool> IsDuplicateAsync(long pingId)
    {
        try
        {
            var database = _redis.GetDatabase();

            var isFirstDelivery = await database.StringSetAsync($"{ProcessedKeyPrefix}{_groupId}:{pingId}", 1, DeduplicationWindow, When.NotExists);

            return !isFirstDelivery;
        }
        catch (Exception ex) when (ex is RedisException or RedisTimeoutException)
        {
            // Without Redis a duplicate may get through, which beats stopping consumption.
            _logger.LogKafkaDeduplicationUnavailable(ex, pingId);

            return false;
        }
    }

    private void Commit(ConsumeResult<Null, Ping> consumeResult)
    {
        try
        {
            _consumer.Commit(consumeResult);
        }
        catch (KafkaException ex)
        {
            // The next successful commit covers this offset too; if the partition moves first, its new owner re-reads from the last commit.
            _logger.LogKafkaCommitFailed(ex, consumeResult.TopicPartitionOffset.ToString());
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