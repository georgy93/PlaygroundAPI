namespace Playground.Application.Common.Notifications;

public sealed record OrderChangedNotification(int OrderNumber, string Status, DateTime ChangedAt)
{
    public const string Type = "order-changed";
}
