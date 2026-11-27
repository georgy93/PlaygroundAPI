namespace Playground.Application.Interfaces;

public interface IResponseCacheService
{
    Task<string> GetCachedResponseAsync(string key, CancellationToken cancellationToken = default);

    Task CacheResponseAsync(string key, object response, TimeSpan timeToLive, CancellationToken cancellationToken = default);

    Task RemoveCacheResponseAsync(string key, CancellationToken cancellationToken = default);

    public static bool IsValidResponse(string response) => !string.IsNullOrEmpty(response);
}
