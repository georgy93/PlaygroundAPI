namespace Playground.Infrastructure.DistributedLocking;

using Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

/// <summary>
/// Redis lock with a lease: <c>SET key token NX PX lease</c>, renewed while held, released with a check-and-delete.
/// <para>
/// The random token identifies the holder: renew and release only act if the key still holds OUR token, so an instance
/// whose lease expired can never extend or delete a lock another instance has acquired since.
/// If the holder crashes, the lock is free again after <see cref="DistributedLockSettings.LeaseDuration"/>.
/// </para>
/// <para>
/// Single Redis node (not Redlock): if Redis fails over and loses the key, two holders are possible for a short time.
/// Fine for "don't do the same background work twice"; not a guarantee for correctness-critical mutual exclusion.
/// </para>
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

        // LockTake = SET NX PX: atomically "take it if nobody has it".
        if (!await database.LockTakeAsync(key, token, settings.LeaseDuration))
            return null;

        return new DistributedLockHandle(
            name,
            // LockExtend / LockRelease only act if the key still holds our token (checked atomically in Redis).
            keepAliveAsync: _ => database.LockExtendAsync(key, token, settings.LeaseDuration),
            settings.KeepAliveInterval,
            releaseAsync: async () => await database.LockReleaseAsync(key, token),
            logger);
    }
}
