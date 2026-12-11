namespace Playground.Persistence.EntityFramework;

using Application.Common;
using Ardalis.GuardClauses;
using Domain.Entities;
using Domain.Entities.Aggregates.OrderAggregate;
using Domain.SeedWork;
using Extensions;
using MediatR;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Reflection;

/// <summary>
/// Add-Migration Initial
/// Update-Database
/// https://docs.microsoft.com/en-us/ef/core/modeling/constructors readonly props
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>, IUnitOfWork
{
    public const string DEFAULT_SCHEMA = "playground";

    private readonly IMediator _mediator;
    private readonly ILogger<AppDbContext> _logger;

    // Post-commit domain events taken from the entities on save, waiting for the data to be committed.
    private readonly List<INotification> _pendingPostCommitEvents = [];

    private IDbContextTransaction _currentTransaction;

    protected AppDbContext() { }

    public AppDbContext(DbContextOptions options) : base(options) { }

    public AppDbContext(DbContextOptions options, IMediator mediator, ILogger<AppDbContext> logger)
        : base(options)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public DbSet<RefreshToken> RefreshTokens { get; init; }

    public DbSet<Order> Orders { get; init; }

    public DbSet<VersionedEntity> VersionedEntities { get; init; }

    public bool HasActiveTransaction => _currentTransaction is not null;

    public IDbContextTransaction GetCurrentTransaction() => _currentTransaction;

    public async Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken)
    {
        // Domain events are dispatched in two phases:
        // A) In-transaction events: right BEFORE SaveChanges. The changes made by their handlers through this scoped
        //    DbContext are committed in the same transaction as the aggregate (all or nothing).
        await this.DispatchInTransactionDomainEventsAsync(_mediator, cancellationToken);

        // B) Post-commit events (IPostCommitDomainEvent): right AFTER the commit, for side effects outside the DB
        //    (e.g. cache eviction). Taken from the entities now, so they are dispatched once; discarded if the save fails.
        _pendingPostCommitEvents.AddRange(this.TakePostCommitDomainEvents());

        int result;
        try
        {
            // After executing this line all the changes (from the Command Handler and in-transaction Domain Event Handlers)
            // performed through the DbContext will be saved
            result = await SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DiscardPostCommitDomainEvents();
            throw;
        }

        // Without an explicit transaction, SaveChanges has already committed. Inside one, the events wait for
        // its commit (or are discarded on rollback): see PostCommitDomainEventsInterceptor.
        if (Database.CurrentTransaction is null)
            await DispatchPostCommitDomainEventsAsync();

        return result > 0;
    }

    internal async Task DispatchPostCommitDomainEventsAsync()
    {
        if (_pendingPostCommitEvents.Count == 0)
            return;

        var domainEvents = _pendingPostCommitEvents.ToList();
        _pendingPostCommitEvents.Clear();

        foreach (var domainEvent in domainEvents)
        {
            try
            {
                // The data is already committed: run the side effects even if the request has been aborted meanwhile.
                await _mediator.Publish(domainEvent, CancellationToken.None);
            }
            catch (Exception ex)
            {
                // Rethrowing would report a failure for a change that IS persisted, so log and carry on.
                _logger?.LogError(ex, "Handling post-commit domain event {DomainEvent} failed. The data was already committed.", domainEvent.GetType().Name);
            }
        }
    }

    internal void DiscardPostCommitDomainEvents() => _pendingPostCommitEvents.Clear();

    // Call this only when we are saving outbox messages or persisting operations that have not produced domain events
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Concurrency:
        // https://www.learnentityframeworkcore.com/concurrency
        // https://stackoverflow.com/questions/33928136/mongodb-optimistic-concurrency-control-with-net
        // https://docs.microsoft.com/en-us/ef/core/saving/concurrency
        // https://dotnetcoretutorials.com/2020/07/17/rowversion-vs-concurrencytoken-in-entityframework-efcore/
        // https://github.com/mikeckennedy/optimistic_concurrency_mongodb_dotnet/blob/master/src/MongoDB.Kennedy/ConcurrentDataContext.cs

        return await base.SaveChangesAsync(cancellationToken);
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (HasActiveTransaction)
            return null;

        _currentTransaction = await Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        return _currentTransaction;
    }

    public async Task CommitTransactionAsync(IDbContextTransaction transaction)
    {
        Guard.Against.Null(transaction);

        if (transaction != _currentTransaction)
            throw new InvalidOperationException($"Transaction {transaction.TransactionId} is not current");

        try
        {
            await SaveChangesAsync(CancellationToken.None);
            await transaction.CommitAsync(CancellationToken.None);
        }
        catch
        {
            await RollbackTransactionAsync();
            throw;
        }
        finally
        {
            await DisposeTransactionAsync();
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (!HasActiveTransaction)
            return;

        try
        {
            await _currentTransaction.RollbackAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Rolling back transaction {TransactionId} failed.", _currentTransaction.TransactionId);
        }

        await DisposeTransactionAsync();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        base.OnModelCreating(builder);
    }

    private async Task DisposeTransactionAsync()
    {
        if (!HasActiveTransaction)
            return;

        var transaction = _currentTransaction;
        _currentTransaction = null;

        try
        {
            await transaction.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Disposing transaction {TransactionId} failed.", transaction.TransactionId);
        }
    }
}