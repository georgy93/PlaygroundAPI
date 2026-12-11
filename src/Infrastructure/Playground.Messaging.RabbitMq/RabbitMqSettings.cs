namespace Playground.Messaging.RabbitMq;

internal sealed record RabbitMqSettings
{
    public string ClientProvidedConnectionName { get; init; }

    public string HostName { get; init; }

    public int Port { get; init; } = 5672;

    public string VirtualHost { get; init; } = "/";

    public string UserName { get; init; }

    public string Password { get; init; }

    public TimeSpan ConnectionTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>After a failed connection attempt, further attempts fail fast for this long instead of each waiting <see cref="ConnectionTimeout"/>.</summary>
    public TimeSpan ConnectFailureCooldown { get; init; } = TimeSpan.FromSeconds(10);

    public string ExchangeName { get; init; } = "playground.integration-events";

    /// <summary>An unroutable message fails the publish (the event stays in the outbox) instead of being dropped by the broker.</summary>
    public bool MandatoryPublish { get; init; } = true;

    /// <summary>Immediate retries of a publish interrupted by a connection/channel problem (e.g. during automatic recovery).</summary>
    public int PublishRetryCount { get; init; } = 2;

    /// <summary>Dead-lettered messages go to "{QueueName}.dead-letter".</summary>
    public string QueueName { get; init; } = "playground.api";

    public ushort PrefetchCount { get; init; } = 10;

    /// <summary>Retries of a failed message before the broker moves it to the dead-letter queue (3 = up to 4 attempts in all).</summary>
    public int DeliveryLimit { get; init; } = 3;
}
