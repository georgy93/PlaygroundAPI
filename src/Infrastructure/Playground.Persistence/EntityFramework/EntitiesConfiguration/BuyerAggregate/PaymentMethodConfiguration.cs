namespace Playground.Persistence.EntityFramework.EntitiesConfiguration.BuyerAggregate;

using Domain.Entities.Aggregates.BuyerAggregate;

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.Property(paymentMethod => paymentMethod.CardType)
            .HasConversion(cardType => cardType.Value, value => CardType.FromValue(value))
            .IsRequired();
    }
}
