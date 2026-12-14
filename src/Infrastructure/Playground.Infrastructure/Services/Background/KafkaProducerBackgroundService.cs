namespace Playground.Infrastructure.Services.Background;

using Application.Interfaces;
using Confluent.Kafka;
using Domain.ValueObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Playground.Messaging.Kafka.Serialization.Json;

internal sealed class KafkaProducerBackgroundService : SingleInstanceBackgroundService
{
    private const string Topic = "ping-pong";

    private readonly IProducer<Null, Ping> _producer;
    private readonly IIdGenerator _idGenerator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;

    public KafkaProducerBackgroundService(IServiceScopeFactory scopeFactory, IIdGenerator idGenerator, TimeProvider timeProvider, IConfiguration configuration, ILogger<KafkaProducerBackgroundService> logger)
        : base(scopeFactory, logger)
    {
        _idGenerator = idGenerator;
        _timeProvider = timeProvider;
        _logger = logger;

        var cfg = new ProducerConfig
        {
            BootstrapServers = configuration.GetConnectionString("Kafka"),
            ClientId = "PingProducer",
            LingerMs = 0,
            Acks = Acks.None,
            EnableDeliveryReports = false, // fire & forget config
            EnableBackgroundPoll = true
        };

        _producer = new ProducerBuilder<Null, Ping>(cfg)
            .SetValueSerializer(new JsonMessageSerializer<Ping>())
            .SetErrorHandler((_, error) => logger.LogKafkaProducerError(error.Reason))
            .Build();
    }

    protected override string LockName => "kafka-ping-producer";

    protected override TimeSpan Period => TimeSpan.FromSeconds(5);

    protected override async Task ExecuteOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var ping = new Ping(_idGenerator.NewId(), _timeProvider.GetUtcNow().UtcDateTime);

        await _producer.ProduceAsync(Topic, new Message<Null, Ping> { Value = ping }, cancellationToken);

        _logger.LogKafkaPing(ping.Id);
    }

    public override void Dispose()
    {
        _producer.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
