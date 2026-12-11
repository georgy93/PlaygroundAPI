namespace Playground.Domain.Entities;

public sealed class RefreshToken : Entity<int>
{
    private RefreshToken() { }

    public string TokenHash { get; private init; }

    public string JwtId { get; private init; }

    public string UserId { get; private init; } // NO Direct reference to User!

    public DateTime CreationDate { get; private init; }

    public DateTime ExpiryDate { get; private init; }

    public bool Used { get; private set; }

    public bool Invalidated { get; private set; }

    public bool IsExpired(DateTime now) => now >= ExpiryDate;

    public void Use() => Used = true;

    public void Invalidate() => Invalidated = true;

    public static RefreshToken New(string tokenHash, string jwtId, string userId, DateTime creationDate, DateTime expiryDate) => new()
    {
        TokenHash = Guard.Against.NullOrWhiteSpace(tokenHash),
        JwtId = Guard.Against.NullOrWhiteSpace(jwtId),
        UserId = Guard.Against.NullOrWhiteSpace(userId),
        CreationDate = creationDate,
        ExpiryDate = expiryDate
    };
}
