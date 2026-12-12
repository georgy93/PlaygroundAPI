namespace Playground.Infrastructure.RateLimiting;

using StackExchange.Redis;

/// <summary>One count per key for every instance of the API. Redis expires the key, so instance clocks don't matter.</summary>
internal sealed class RedisFixedWindowCounter(IConnectionMultiplexer redis) : IFixedWindowCounter
{
    // Atomic: the count and its expiry can't get out of step; a key that somehow lost its expiry gets one again.
    private const string CountScript = """
        local count = redis.call('INCRBY', KEYS[1], ARGV[1])
        local ttl = redis.call('PTTL', KEYS[1])
        if ttl < 0 then
            redis.call('PEXPIRE', KEYS[1], ARGV[2])
            ttl = tonumber(ARGV[2])
        end
        return { count, ttl }
        """;

    // Far above a normal Redis round trip, far below the client's 5 s timeout that every request would otherwise wait out.
    private static readonly TimeSpan RedisTimeout = TimeSpan.FromMilliseconds(250);

    public async ValueTask<FixedWindowCount> IncrementAsync(string key, int permits, TimeSpan window, CancellationToken cancellationToken)
    {
        if (!redis.IsConnected)
            throw new RedisConnectionException(ConnectionFailureType.UnableToConnect, CommandFlags.None, "Redis is not connected.", innerException: null, CommandStatus.WaitingToBeSent);

        var redisDatabase = redis.GetDatabase();

        var result = (RedisResult[])await redisDatabase
            .ScriptEvaluateAsync(CountScript, [new RedisKey(key)], [permits, (long)window.TotalMilliseconds])
            .WaitAsync(RedisTimeout, cancellationToken);

        return new FixedWindowCount((long)result[0], TimeSpan.FromMilliseconds((long)result[1]));
    }
}
