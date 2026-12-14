namespace Playground.Domain.Events;

public sealed record BuyerAndPaymentMethodVerifiedDomainEvent(Buyer Buyer, PaymentMethod Payment, SnowflakeId OrderId) : INotification;
