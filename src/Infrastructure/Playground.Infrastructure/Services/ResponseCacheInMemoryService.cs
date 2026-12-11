namespace Playground.Infrastructure.Services;

using Application.Interfaces;
using Microsoft.Extensions.Caching.Hybrid;
using System.Text.Json;

internal sealed class ResponseCacheInMemoryService : IResponseCacheService
{
    // Read-only lookup: on a miss the factory returns null and nothing is written to the cache.
    private static readonly HybridCacheEntryOptions ReadOnlyOptions = new()
    {
        Flags = HybridCacheEntryFlags.DisableLocalCacheWrite | HybridCacheEntryFlags.DisableDistributedCacheWrite
    };

    private readonly HybridCache _hybridCache;

    public ResponseCacheInMemoryService(HybridCache hybridCache)
    {
        _hybridCache = hybridCache;
    }

    public async Task<string> GetCachedResponseAsync(string key, CancellationToken cancellationToken = default) =>
        await _hybridCache.GetOrCreateAsync(
            key,
            static _ => ValueTask.FromResult<string>(null),
            ReadOnlyOptions,
            cancellationToken: cancellationToken);

    public async Task RemoveCacheResponseAsync(string key, CancellationToken cancellationToken = default) =>
        await _hybridCache.RemoveAsync(key, cancellationToken);

    public async Task CacheResponseAsync(string key, object response, TimeSpan timeToLive, CancellationToken cancellationToken = default)
    {
        if (response is null)
            return;

        var serializedResponse = JsonSerializer.Serialize(response);

        await _hybridCache.SetAsync(
            key,
            serializedResponse,
            new HybridCacheEntryOptions
            {
                Expiration = timeToLive,
                LocalCacheExpiration = timeToLive
            },
            cancellationToken: cancellationToken);
    }
}
