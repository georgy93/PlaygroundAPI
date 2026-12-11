namespace Playground.Infrastructure.Identity;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging;
using Services;
using StackExchange.Redis;

internal sealed class BlocklistJwtBearerEvents(ITokenBlocklist blocklist, ILogger<BlocklistJwtBearerEvents> logger) : JwtBearerEvents
{
    public override async Task TokenValidated(TokenValidatedContext context)
    {
        var tokenId = context.SecurityToken.Id;

        if (string.IsNullOrEmpty(tokenId))
        {
            context.Fail("The token has no jti claim, so it can't be revoked.");
            return;
        }

        try
        {
            if (await blocklist.IsBlockedAsync(tokenId))
                context.Fail("The token has been revoked.");
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            // Fails open: a Redis outage doesn't lock every user out, and a revoked token still expires within TokenLifetime.
            logger.LogWarning(ex, "Could not check token {TokenId} against the blocklist; accepting it.", tokenId);
        }
    }
}
