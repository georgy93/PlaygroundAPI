namespace Playground.Messaging.RabbitMq;

internal record RabbitMqSettings
{
    public string ClientProvidedConnectionName { get; init; }

    public string HostName { get; init; }

    public int Port { get; init; } = 5672;

    public string VirtualHost { get; init; } = "/";

    public string UserName { get; init; }

    public string Password { get; init; }

    /// <summary>How long one connection attempt may take before it fails.</summary>
    public TimeSpan ConnectionTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// After a failed connection attempt, further attempts fail immediately for this long, so callers (e.g. a request
    /// publishing after its commit) don't each wait <see cref="ConnectionTimeout"/> while the broker is down.
    /// Unpublished events are retried by the outbox background job.
    /// </summary>
    public TimeSpan ConnectFailureCooldown { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Durable topic exchange the integration events are published to; routing key = event type name.</summary>
    public string ExchangeName { get; init; } = "playground.integration-events";

    /// <summary>
    /// Publish with mandatory = true: a message that no queue is bound to receive is returned and the publish fails
    /// (the event stays in the outbox) instead of being silently dropped by the broker.
    /// Until a consumer binds a queue to the exchange, every publish fails.
    /// </summary>
    public bool MandatoryPublish { get; init; } = true;

    /// <summary>Immediate retries of a publish interrupted by a connection/channel problem (e.g. during automatic recovery).</summary>
    public int PublishRetryCount { get; init; } = 2;

    /// <summary>This application's queue; bound to the exchange once per consumed event type. Failed messages go to "{QueueName}.dead-letter".</summary>
    public string QueueName { get; init; } = "playground.api";

    /// <summary>Unacknowledged messages the broker sends this consumer at a time.</summary>
    public ushort PrefetchCount { get; init; } = 10;

    /// <summary>Retries of a failed message before the broker moves it to the dead-letter queue (3 = up to 4 attempts in all).</summary>
    public int DeliveryLimit { get; init; } = 3;
}
