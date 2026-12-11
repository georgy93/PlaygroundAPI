namespace Playground.Infrastructure.Identity;

internal record JwtSettings
{
    public string Secret { get; init; }

    public string Issuer { get; init; }

    public string Audience { get; init; }

    public TimeSpan TokenLifetime { get; init; }

    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromSeconds(30);
}
