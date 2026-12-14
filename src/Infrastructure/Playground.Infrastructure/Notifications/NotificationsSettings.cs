namespace Playground.Infrastructure.Notifications;

internal sealed record NotificationsSettings
{
    public const string SectionName = "Notifications";

    public NotificationsTransport Transport { get; init; } = NotificationsTransport.Redis;

    public string RedisChannel { get; init; } = "playground:notifications";
}

internal enum NotificationsTransport
{
    Redis,
    InMemory
}
