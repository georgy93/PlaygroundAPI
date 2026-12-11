namespace Playground.Persistence.EntityFramework;

using Application.Common;
using Application.Services;
using MediatR;
using Microsoft.Extensions.Logging;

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

        // With EnableRetryOnFailure, a transient failure re-runs the whole transaction, handler included.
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
            // Don't fail the request: the change is committed and its events are in the outbox.
            logger.LogError(ex, "Publishing the integration events of {CommandName} (transaction {TransactionId}) failed. The outbox job will retry.", commandName, transactionId);
        }
    }
}
