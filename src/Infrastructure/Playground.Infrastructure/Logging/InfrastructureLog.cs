namespace Playground.Infrastructure.Logging;

using Domain.ValueObjects;
using Microsoft.Extensions.Logging;

internal static partial class InfrastructureLog
{
    [LoggerMessage(LogLevel.Warning, "Could not check token {TokenId} against the blocklist; accepting it.")]
    public static partial void LogBlocklistCheckFailed(this ILogger logger, Exception exception, string tokenId);

    [LoggerMessage(LogLevel.Warning, "Reuse of a rotated refresh token of user {UserId}, revoking all of their refresh tokens")]
    public static partial void LogRefreshTokenReuse(this ILogger logger, string userId);

    [LoggerMessage(LogLevel.Warning, "Refresh rejected because of an invalid access token")]
    public static partial void LogRefreshWithInvalidAccessToken(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Information, "Published integration event {EventId} ({EventType}).")]
    public static partial void LogIntegrationEventPublished(this ILogger logger, Guid eventId, string eventType);

    [LoggerMessage(LogLevel.Error, "Publishing integration event {EventId} ({EventType}) failed. The outbox job will retry it.")]
    public static partial void LogIntegrationEventPublishFailed(this ILogger logger, Exception exception, Guid eventId, string eventType);

    [LoggerMessage(LogLevel.Error, "Could not mark integration event {EventId} as failed.")]
    public static partial void LogIntegrationEventMarkFailedFailed(this ILogger logger, Exception exception, Guid eventId);

    [LoggerMessage(LogLevel.Debug, "Handled {EventType} {EventId}.")]
    public static partial void LogIntegrationEventHandled(this ILogger logger, string eventType, Guid eventId);

    [LoggerMessage(LogLevel.Debug, "RabbitMQ is unavailable; outbox relay skipped this run.")]
    public static partial void LogOutboxRelaySkipped(this ILogger logger);

    [LoggerMessage(LogLevel.Information, "Deleted {Count} expired refresh tokens")]
    public static partial void LogExpiredRefreshTokensDeleted(this ILogger logger, int count);

    [LoggerMessage(LogLevel.Debug, "{Service}: lock {LockName} is held by another instance, skipping this run.")]
    public static partial void LogBackgroundRunSkipped(this ILogger logger, string service, string lockName);

    [LoggerMessage(LogLevel.Warning, "{Service}: lock {LockName} was lost during the run, which was stopped.")]
    public static partial void LogBackgroundRunLockLost(this ILogger logger, string service, string lockName);

    [LoggerMessage(LogLevel.Error, "{Service}: run failed, retrying on the next tick.")]
    public static partial void LogBackgroundRunFailed(this ILogger logger, Exception exception, string service);

    [LoggerMessage(LogLevel.Warning, "Failed to release distributed lock {LockName}. It will be freed when its connection closes / lease expires.")]
    public static partial void LogLockReleaseFailed(this ILogger logger, Exception exception, string lockName);

    [LoggerMessage(LogLevel.Warning, "Keep-alive of distributed lock {LockName} failed.")]
    public static partial void LogLockKeepAliveFailed(this ILogger logger, Exception exception, string lockName);

    [LoggerMessage(LogLevel.Warning, "Distributed lock {LockName} was lost. Signalling the holder to stop.")]
    public static partial void LogLockLost(this ILogger logger, string lockName);

    [LoggerMessage(LogLevel.Warning, "The rate limiting store is unavailable; requests are let through until it is back.")]
    public static partial void LogRateLimitStoreUnavailable(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Could not push a {NotificationType} notification.")]
    public static partial void LogUserNotificationFailed(this ILogger logger, Exception exception, string notificationType);

    [LoggerMessage(LogLevel.Warning, "Could not deliver a notification received from Redis.")]
    public static partial void LogReceivedNotificationFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "Subscribing to the notifications channel failed; it is retried when the connection to Redis is restored.")]
    public static partial void LogNotificationSubscriptionFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "Outgoing HTTP request failed: {Request}")]
    public static partial void LogOutgoingRequestFailed(this ILogger logger, Exception exception, string request);

    [LoggerMessage(LogLevel.Information, "Consumer stopped")]
    public static partial void LogKafkaConsumerStopped(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "Consumer for topic '{Topic}'. Error: {ErrorReason}")]
    public static partial void LogKafkaConsumeFailed(this ILogger logger, Exception exception, string topic, string errorReason);

    [LoggerMessage(LogLevel.Warning, "Committing the offset after {TopicPartitionOffset} failed")]
    public static partial void LogKafkaCommitFailed(this ILogger logger, Exception exception, string topicPartitionOffset);

    [LoggerMessage(LogLevel.Information, "Ping {Id} was already processed within the deduplication window, skipping it")]
    public static partial void LogKafkaDuplicateSkipped(this ILogger logger, long id);

    [LoggerMessage(LogLevel.Warning, "Redis is unavailable, processing ping {Id} without the duplicate check")]
    public static partial void LogKafkaDeduplicationUnavailable(this ILogger logger, Exception exception, long id);

    [LoggerMessage(LogLevel.Information, "Ping {Id}")]
    public static partial void LogKafkaPing(this ILogger logger, long id);

    [LoggerMessage(LogLevel.Information, "Pong {Id} after {DelayMs} ms delay")]
    public static partial void LogKafkaPong(this ILogger logger, long id, double delayMs);

    [LoggerMessage(LogLevel.Error, "Error occured")]
    public static partial void LogKafkaPongFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "Kafka producer error: {Reason}")]
    public static partial void LogKafkaProducerError(this ILogger logger, string reason);
}
