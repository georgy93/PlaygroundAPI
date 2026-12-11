namespace Playground.Infrastructure.DistributedLocking;

using Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

/// <summary>
/// Single Redis node, not Redlock: if Redis fails over and loses the key, two instances can briefly hold the lock.
/// Fine for keeping background work single-instance; not for correctness-critical mutual exclusion.
/// </summary>
internal sealed class RedisDistributedLock(IConnectionMultiplexer redis, IOptions<DistributedLockSettings> options, ILogger<RedisDistributedLock> logger)
    : IDistributedLock
{
    public async Task<IDistributedLockHandle> TryAcquireAsync(string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = options.Value;
        var key = new RedisKey($"{settings.KeyPrefix}:lock:{name}");
        var token = new RedisValue(Guid.NewGuid().ToString("N"));
        var database = redis.GetDatabase();

        if (!await database.LockTakeAsync(key, token, settings.LeaseDuration))
            return null;

        return new DistributedLockHandle(
            name,
            keepAliveAsync: _ => database.LockExtendAsync(key, token, settings.LeaseDuration),
            settings.KeepAliveInterval,
            releaseAsync: async () => await database.LockReleaseAsync(key, token),
            logger);
    }
}
