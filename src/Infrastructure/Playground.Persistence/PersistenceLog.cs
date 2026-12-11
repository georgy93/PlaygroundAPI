namespace Playground.Persistence;

using Microsoft.Extensions.Logging;

internal static partial class PersistenceLog
{
    [LoggerMessage(LogLevel.Debug, "Begin transaction {TransactionId} for {CommandName}.")]
    public static partial void LogTransactionBegun(this ILogger logger, Guid transactionId, string commandName);

    [LoggerMessage(LogLevel.Debug, "Committed transaction {TransactionId} for {CommandName}.")]
    public static partial void LogTransactionCommitted(this ILogger logger, Guid transactionId, string commandName);

    [LoggerMessage(LogLevel.Error, "Publishing the integration events of {CommandName} (transaction {TransactionId}) failed. The outbox job will retry.")]
    public static partial void LogIntegrationEventsPublishFailed(this ILogger logger, Exception exception, string commandName, Guid transactionId);

    [LoggerMessage(LogLevel.Error, "Handling post-commit domain event {DomainEvent} failed. The data was already committed.")]
    public static partial void LogPostCommitDomainEventFailed(this ILogger logger, Exception exception, string domainEvent);

    [LoggerMessage(LogLevel.Warning, "Rolling back transaction {TransactionId} failed.")]
    public static partial void LogTransactionRollbackFailed(this ILogger logger, Exception exception, Guid transactionId);

    [LoggerMessage(LogLevel.Warning, "Disposing transaction {TransactionId} failed.")]
    public static partial void LogTransactionDisposeFailed(this ILogger logger, Exception exception, Guid transactionId);
}
