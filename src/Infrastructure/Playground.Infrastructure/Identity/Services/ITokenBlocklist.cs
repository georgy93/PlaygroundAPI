namespace Playground.Infrastructure.Identity.Services;

public interface ITokenBlocklist
{
    Task BlockAsync(string tokenId, DateTimeOffset tokenExpiresAt);

    Task<bool> IsBlockedAsync(string tokenId);
}
