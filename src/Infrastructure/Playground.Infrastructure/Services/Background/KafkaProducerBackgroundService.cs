namespace Playground.Infrastructure.Services.Background;

using Confluent.Kafka;
using Domain.ValueObjects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Playground.Messaging.Kafka.Serialization.Json;

/// <summary>
/// Produces a "ping" every 5 seconds. Single instance: one ping per period for the whole cluster, not one per API instance.
/// </summary>
internal class KafkaProducerBackgroundService : SingleInstanceBackgroundService
{
    private const string Topic = "ping-pong";

    private readonly IProducer<Null, Ping> _producer;

    public KafkaProducerBackgroundService(IServiceScopeFactory scopeFactory, ILogger<KafkaProducerBackgroundService> logger)
        : base(scopeFactory, logger)
    {
        var cfg = new ProducerConfig
        {
            BootstrapServers = "kafka:9092",
            ClientId = "PingProducer",
            LingerMs = 0,
            Acks = Acks.None,
            EnableDeliveryReports = false, // fire & forget config
            EnableBackgroundPoll = true
        };

        _producer = new ProducerBuilder<Null, Ping>(cfg)
            .SetValueSerializer(new JsonMessageSerializer<Ping>())
            .SetErrorHandler((_, error) => logger.LogError("Kafka producer error: {Reason}", error.Reason))
            .Build();
    }

    protected override string LockName => "kafka-ping-producer";

    protected override TimeSpan Period => TimeSpan.FromSeconds(5);

    protected override async Task ExecuteOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var ping = new Ping(Random.Shared.Next(1, 101), DateTime.UtcNow);

        await _producer.ProduceAsync(Topic, new Message<Null, Ping> { Value = ping }, cancellationToken);
    }

    public override void Dispose()
    {
        _producer.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
