namespace Playground.Infrastructure.Notifications;

using Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;

/// <summary>Publishes to Redis, so the streams open on every instance are reached: see <see cref="RedisNotificationSubscriber"/>.</summary>
internal sealed class RedisUserNotifier(IConnectionMultiplexer redis, IOptions<NotificationsSettings> settings, ILogger<RedisUserNotifier> logger) : IUserNotifier
{
    public async Task NotifyAsync<T>(string userEmail, string type, T payload, CancellationToken cancellationToken)
    {
        try
        {
            var payload = JsonSerializer.SerializeToElement(payload, JsonSerializerOptions.Web);
            var notification = new NotificationMessage(userEmail, type, payload);
            var message = JsonSerializer.Serialize(notification, JsonSerializerOptions.Web);

            var subscriber = redis.GetSubscriber();

            await subscriber.PublishAsync(RedisChannel.Literal(settings.Value.RedisChannel), message, CommandFlags.FireAndForget);
        }
        catch (Exception ex)
        {
            logger.LogUserNotificationFailed(ex, type);
        }
    }
}

internal sealed record NotificationMessage(string Recipient, string Type, JsonElement Data);