namespace Playground.Infrastructure.Services.Background;

using Domain.Entities;
using Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>Deletes expired refresh tokens. Used ones are kept until they expire, because reuse detection needs them.</summary>
internal class RefreshTokenCleanupBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<JwtSettings> jwtSettings,
    TimeProvider timeProvider,
    ILogger<RefreshTokenCleanupBackgroundService> logger)
    : SingleInstanceBackgroundService(scopeFactory, logger)
{
    private const int BatchSize = 1000;

    protected override string LockName => "refresh-token-cleanup";

    protected override TimeSpan Period => jwtSettings.Value.RefreshTokenCleanupInterval;

    protected override async Task ExecuteOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var refreshTokens = services.GetRequiredService<IRefreshTokenRepository>();
        var now = timeProvider.GetUtcNow().UtcDateTime;

        int deleted;
        var totalDeleted = 0;

        do
        {
            deleted = await refreshTokens.DeleteExpiredAsync(now, BatchSize, cancellationToken);
            totalDeleted += deleted;
        }
        while (deleted == BatchSize);

        if (totalDeleted > 0)
            logger.LogInformation("Deleted {Count} expired refresh tokens", totalDeleted);
    }
}
