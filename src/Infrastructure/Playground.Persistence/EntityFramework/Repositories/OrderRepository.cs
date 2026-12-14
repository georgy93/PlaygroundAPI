namespace Playground.Persistence.EntityFramework.Repositories;

using Abstract;
using Domain.Entities.Aggregates.OrderAggregate;
using Domain.ValueObjects;

internal sealed class OrderRepository : EFRepository<long, Order>, IOrderRepository
{
    public OrderRepository(AppDbContext appDbContext) : base(appDbContext)
    { }

    public override async Task<Order> LoadAsync(long id, CancellationToken cancellationToken) => await DbSet
        .Include(o => o.OrderItems)
        .FirstOrDefaultAsync(o => o.Id == new SnowflakeId(id), cancellationToken);

    // The base uses Find, which needs the key's own type (SnowflakeId), not a long.
    public override async ValueTask<bool> ExistsAsync(long id, CancellationToken cancellationToken)
        => await DbSet.AnyAsync(o => o.Id == new SnowflakeId(id), cancellationToken);
}
