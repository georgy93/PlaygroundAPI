namespace Playground.Persistence.EntityFramework.EntitiesConfiguration.BuyerAggregate;

using Domain.Entities.Aggregates.BuyerAggregate;

internal sealed class BuyerConfiguration : IEntityTypeConfiguration<Buyer>
{
    public void Configure(EntityTypeBuilder<Buyer> builder)
    {
        builder.ToTable("Buyers", AppDbContext.DEFAULT_SCHEMA);

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id)
            .UseHiLo("buyerseq", AppDbContext.DEFAULT_SCHEMA);

        builder.Property<int>("_versionId").HasColumnName("VersionId").IsConcurrencyToken();

        builder
            .ConfigureFullName()
            .ConfigureEmail()
            .ConfigureUserId()
            .ConfigureNotificationSettings();
    }
}

internal static class BuyerBuilderExtensions
{
    public static EntityTypeBuilder<Buyer> ConfigureFullName(this EntityTypeBuilder<Buyer> builder) => builder.OwnsOne(buyer => buyer.FullName, a =>
    {
        a.Property(fn => fn.FirstName).HasColumnName(nameof(Buyer.FullName.FirstName)).HasMaxLength(255).IsRequired();
        a.Property(fn => fn.Surname).HasColumnName(nameof(Buyer.FullName.Surname)).HasMaxLength(255).IsRequired();
        a.Property(fn => fn.LastName).HasColumnName(nameof(Buyer.FullName.LastName)).HasMaxLength(255).IsRequired();
    });

    public static EntityTypeBuilder<Buyer> ConfigureEmail(this EntityTypeBuilder<Buyer> builder) => builder.OwnsOne(buyer => buyer.Email, a =>
    {
        a.Property(p => p.Value)
            .HasColumnName(nameof(Buyer.Email))
            .HasMaxLength(255)
            .IsRequired();

        a.HasIndex(e => e.Value)
            .HasDatabaseName("unique_buyers_email_idx")
            .IsUnique();
    });

    public static EntityTypeBuilder<Buyer> ConfigureUserId(this EntityTypeBuilder<Buyer> builder)
    {
        builder.Property(buyer => buyer.UserId)
            .HasColumnName(nameof(Buyer.UserId))
            .HasConversion(userId => userId.Value, value => new UserId(value))
            .IsRequired();

        builder.HasIndex(buyer => buyer.UserId)
            .HasDatabaseName("unique_buyers_user_id_idx")
            .IsUnique(true);

        return builder;
    }

    // A complex type, not an owned one: owned instances are tracked by reference, so buyers could not share NotificationSettings.Default.
    public static EntityTypeBuilder<Buyer> ConfigureNotificationSettings(this EntityTypeBuilder<Buyer> builder)
    {
        builder.ComplexProperty(buyer => buyer.NotificationSettings, settings =>
        {
            settings.IsRequired();
            settings.Property(s => s.OrderStatusEmails).HasColumnName(nameof(NotificationSettings.OrderStatusEmails));
        });

        return builder;
    }
}
