namespace Playground.Domain.Entities;

using System.Threading;
using System.Threading.Tasks;

public interface IRefreshTokenRepository
{
    void Add(RefreshToken refreshToken);

    Task<RefreshToken> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<RefreshToken> FindByJwtIdAsync(string jwtId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<RefreshToken>> GetActiveByUserIdAsync(string userId, DateTime now, CancellationToken cancellationToken = default);

    Task<int> DeleteExpiredAsync(DateTime now, int batchSize, CancellationToken cancellationToken = default);

    /// <returns>false when another request used or invalidated one of the changed tokens first.</returns>
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
}
