namespace Playground.Messaging.RabbitMq;

using Microsoft.Extensions.Logging;

internal static partial class RabbitMqLog
{
    [LoggerMessage(LogLevel.Error, "Consuming queue {QueueName} failed. Retrying in {RetryDelay}.")]
    public static partial void LogConsumeFailed(this ILogger logger, Exception exception, string queueName, TimeSpan retryDelay);

    [LoggerMessage(LogLevel.Information, "Consuming queue {QueueName} for {RoutingKeys}.")]
    public static partial void LogConsumingQueue(this ILogger logger, string queueName, string routingKeys);

    [LoggerMessage(LogLevel.Warning, "The consumer of queue {QueueName} stopped. Setting it up again.")]
    public static partial void LogConsumerStopped(this ILogger logger, string queueName);

    [LoggerMessage(LogLevel.Error, "Handling message {MessageId} ({MessageType}) failed. It is requeued, and dead-lettered to {DeadLetterQueue} after {DeliveryLimit} retries.")]
    public static partial void LogMessageHandlingFailed(this ILogger logger, Exception exception, string messageId, string messageType, string deadLetterQueue, int deliveryLimit);

    [LoggerMessage(LogLevel.Warning, "Could not acknowledge message {MessageId}; the broker will redeliver it.")]
    public static partial void LogMessageSettleFailed(this ILogger logger, Exception exception, string messageId);

    [LoggerMessage(LogLevel.Debug, "Error while closing the RabbitMQ consumer channel.")]
    public static partial void LogConsumerChannelCloseFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Publishing message {MessageId} was interrupted (attempt {Attempt}). Retrying.")]
    public static partial void LogPublishInterrupted(this ILogger logger, Exception exception, string messageId, int attempt);

    [LoggerMessage(LogLevel.Debug, "Error while closing the RabbitMQ publishing channel.")]
    public static partial void LogPublisherChannelCloseFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Debug, "Error while disposing a closed RabbitMQ channel.")]
    public static partial void LogClosedChannelDisposeFailed(this ILogger logger, Exception exception);
}
