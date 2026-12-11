namespace Playground.Infrastructure.Identity.Services;

using Microsoft.Extensions.Options;
using StackExchange.Redis;

internal sealed class RedisTokenBlocklist(IConnectionMultiplexer redis, IOptions<JwtSettings> jwtSettings, TimeProvider timeProvider) : ITokenBlocklist
{
    private const string KeyPrefix = "playground:blocked-token:";

    public async Task BlockAsync(string tokenId, DateTimeOffset tokenExpiresAt)
    {
        // The token is still accepted for ClockSkew after it expires, so the entry must outlive it by as much.
        var timeToLive = tokenExpiresAt + jwtSettings.Value.ClockSkew - timeProvider.GetUtcNow();

        if (timeToLive <= TimeSpan.Zero)
            return;

        var redisDatabase = redis.GetDatabase();

        await redisDatabase.StringSetAsync(KeyPrefix + tokenId, 1, timeToLive);
    }

    public Task<bool> IsBlockedAsync(string tokenId)
    {
        var redisDatabase = redis.GetDatabase();

        return redisDatabase.KeyExistsAsync(KeyPrefix + tokenId);
    }
}