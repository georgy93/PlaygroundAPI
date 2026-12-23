namespace Playground.Infrastructure.Observability;

using Application.Common.Metrics;
using Microsoft.Extensions.Hosting;
using System.Collections.Concurrent;
using ZiggyCreatures.Caching.Fusion;

/// <summary>
/// Counts every cache read once, by what served it: L1 (memory), L2 (Redis) or neither.
/// FusionCache's own counters also include its internal tag lookups, and count an entry invalidated by its tag as a hit.
/// </summary>
internal sealed class CacheMetrics : IHostedService
{
    private const string L1Hit = "l1_hit";
    private const string L2Hit = "l2_hit";
    private const string Miss = "miss";

    private static readonly string TagKeyPrefix = new FusionCacheInternalStrings().TagCacheKeyPrefix;

    private readonly ConcurrentDictionary<string, byte> _foundInL2 = new();

    /// <summary>Exports every result as 0 before the first read. Prometheus only sees increases, so it would miss the reads a new series starts with.</summary>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        Count(L1Hit, 0);
        Count(L2Hit, 0);
        Count(Miss, 0);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Needs <see cref="FusionCacheOptions.EnableSyncEventHandlersExecution"/>, so that finding an entry in L2 is seen before the outcome of the read.</summary>
    public void Observe(IFusionCache cache)
    {
        cache.Events.Distributed.Hit += (_, e) =>
        {
            if (!IsTagLookup(e.Key))
                _foundInL2[e.Key] = 0;
        };

        cache.Events.Hit += (_, e) => Record(e.Key, isHit: true);
        cache.Events.Miss += (_, e) => Record(e.Key, isHit: false);
        cache.Events.FactoryError += (_, e) => Record(e.Key, isHit: false);
    }

    private void Record(string key, bool isHit)
    {
        if (IsTagLookup(key))
            return;

        var foundInL2 = _foundInL2.TryRemove(key, out _);

        Count(isHit ? foundInL2 ? L2Hit : L1Hit : Miss, 1);
    }

    private static void Count(string result, long reads) => PlaygroundMetrics.CacheReads.Add(reads, new KeyValuePair<string, object>("result", result));

    private static bool IsTagLookup(string key) => key.StartsWith(TagKeyPrefix, StringComparison.Ordinal);
}