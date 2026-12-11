namespace Playground.Persistence.EntityFramework.Repositories;

using Domain.Entities;

internal sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _dbContext;

    public RefreshTokenRepository(AppDbContext dbContext) => _dbContext = dbContext;

    public void Add(RefreshToken refreshToken) => _dbContext.RefreshTokens.Add(refreshToken);

    public Task<RefreshToken> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) => _dbContext.RefreshTokens
        .SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public Task<RefreshToken> FindByJwtIdAsync(string jwtId, CancellationToken cancellationToken = default) => _dbContext.RefreshTokens
        .SingleOrDefaultAsync(x => x.JwtId == jwtId, cancellationToken);

    public async Task<IReadOnlyCollection<RefreshToken>> GetActiveByUserIdAsync(string userId, DateTime now, CancellationToken cancellationToken = default) => await _dbContext.RefreshTokens
        .Where(x => x.UserId == userId && !x.Used && !x.Invalidated && x.ExpiryDate > now)
        .ToListAsync(cancellationToken);

    public Task<int> DeleteExpiredAsync(DateTime now, int batchSize, CancellationToken cancellationToken = default) => _dbContext.RefreshTokens
        .Where(x => x.ExpiryDate <= now)
        .Take(batchSize)
        .ExecuteDeleteAsync(cancellationToken);

    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Otherwise querying them again would return the stale tracked instances instead of the current rows.
            foreach (var entry in ex.Entries)
                entry.State = EntityState.Detached;

            return false;
        }
    }
}
