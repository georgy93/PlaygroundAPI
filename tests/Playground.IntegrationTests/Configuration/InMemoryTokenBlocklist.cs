namespace Playground.IntegrationTests.Configuration;

using Infrastructure.Identity.Services;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

internal sealed class InMemoryTokenBlocklist : ITokenBlocklist
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _blockedTokens = new();

    public Task BlockAsync(string tokenId, DateTimeOffset tokenExpiresAt)
    {
        _blockedTokens[tokenId] = tokenExpiresAt;

        return Task.CompletedTask;
    }

    public Task<bool> IsBlockedAsync(string tokenId) => Task.FromResult(_blockedTokens.ContainsKey(tokenId));
}
