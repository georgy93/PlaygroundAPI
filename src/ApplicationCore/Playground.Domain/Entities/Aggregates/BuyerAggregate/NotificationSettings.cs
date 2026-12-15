namespace Playground.Domain.Entities.Aggregates.BuyerAggregate;

public sealed class NotificationSettings : ValueObject
{
    public static readonly NotificationSettings Default = new(orderStatusEmails: true);

    private NotificationSettings() { }

    public NotificationSettings(bool orderStatusEmails)
    {
        OrderStatusEmails = orderStatusEmails;
    }

    public bool OrderStatusEmails { get; private set; }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return OrderStatusEmails;
    }
}
