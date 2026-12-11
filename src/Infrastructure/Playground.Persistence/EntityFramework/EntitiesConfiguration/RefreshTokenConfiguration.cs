namespace Playground.Persistence.EntityFramework.EntitiesConfiguration;

using Domain.Entities;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash)
            .HasMaxLength(64)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        builder.HasIndex(x => x.TokenHash).IsUnique();

        builder.Property(x => x.JwtId)
            .HasMaxLength(64)
            .IsRequired();

        builder.HasIndex(x => x.JwtId).IsUnique();

        builder.Property(x => x.UserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.ExpiryDate);

        // Rotation and revocation update these only if nobody else changed them since the token was read.
        builder.Property(x => x.Used).IsConcurrencyToken();
        builder.Property(x => x.Invalidated).IsConcurrencyToken();
    }
}
