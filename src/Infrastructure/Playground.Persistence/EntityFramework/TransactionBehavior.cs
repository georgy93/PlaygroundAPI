namespace Playground.Persistence.EntityFramework;

using Application.Common;
using Application.Services;
using MediatR;
using Microsoft.Extensions.Logging;

/// <summary>
/// Runs every <see cref="ITransactionalCommand"/> in one database transaction: the handler's changes, the in-transaction
/// domain event handlers' changes and the integration events written to the outbox are committed together.
/// After the commit it publishes that transaction's integration events.
/// <para>
/// Registered after ValidationBehavior, so invalid commands never open a transaction.
/// Commands sent while a transaction is already open (e.g. from a domain event handler) join it.
/// </para>
/// </summary>
internal sealed class TransactionBehavior<TRequest, TResponse>(
    AppDbContext dbContext,
    IOrderingIntegrationEventService orderingIntegrationEventService,
    ILogger<TransactionBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is not ITransactionalCommand || dbContext.HasActiveTransaction)
            return await next(cancellationToken);

        var commandName = typeof(TRequest).Name;

        // Execution strategy: required by EF when connection resiliency (EnableRetryOnFailure) is on, a no-op otherwise.
        // On a transient failure the whole unit (transaction + handler) is retried, never half of it.
        var strategy = dbContext.Database.CreateExecutionStrategy();

        var (response, transactionId) = await strategy.ExecuteAsync(async () =>
        {
            var transaction = await dbContext.BeginTransactionAsync(cancellationToken);

            logger.LogDebug("Begin transaction {TransactionId} for {CommandName}.", transaction.TransactionId, commandName);

            TResponse result;
            try
            {
                result = await next(cancellationToken);
            }
            catch
            {
                // Doesn't throw, so the handler's exception is the one that propagates.
                await dbContext.RollbackTransactionAsync();
                throw;
            }

            // Commit also dispatches the post-commit domain events (PostCommitDomainEventsInterceptor).
            await dbContext.CommitTransactionAsync(transaction);

            logger.LogDebug("Committed transaction {TransactionId} for {CommandName}.", transaction.TransactionId, commandName);

            return (result, transaction.TransactionId);
        });

        // Outside the execution strategy: a retry must never re-run the (already committed) command.
        await PublishIntegrationEventsAsync(transactionId, commandName);

        return response;
    }

    private async Task PublishIntegrationEventsAsync(Guid transactionId, string commandName)
    {
        try
        {
            // The data is committed: publish even if the request has been aborted meanwhile.
            await orderingIntegrationEventService.PublishEventsThroughEventBusAsync(transactionId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            // The command succeeded and its events are safely in the outbox: the background job will publish them.
            // Failing the request here would report a failure for a change that IS committed.
            logger.LogError(ex, "Publishing the integration events of {CommandName} (transaction {TransactionId}) failed. The outbox job will retry.", commandName, transactionId);
        }
    }
}
