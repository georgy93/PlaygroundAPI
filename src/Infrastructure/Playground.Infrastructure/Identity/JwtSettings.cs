namespace Playground.Infrastructure.Identity;

internal sealed record JwtSettings
{
    public string Secret { get; init; }

    public string Issuer { get; init; }

    public string Audience { get; init; }

    public TimeSpan TokenLifetime { get; init; }

    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(7);

    public TimeSpan RefreshTokenCleanupInterval { get; init; } = TimeSpan.FromHours(1);

    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromSeconds(30);
}
