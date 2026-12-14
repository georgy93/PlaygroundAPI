namespace Playground.Infrastructure.Notifications;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Net.ServerSentEvents;
using System.Text.Json;

/// <summary>Hands the notifications published by any instance to the streams open on this one.</summary>
internal sealed class RedisNotificationSubscriber(
    IServiceProvider services,
    NotificationStreams streams,
    IOptions<NotificationsSettings> settings,
    ILogger<RedisNotificationSubscriber> logger) : BackgroundService
{
    private static readonly TimeSpan ConnectionCheckInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Resolved here rather than injected, so that connecting doesn't hold up the start of the app.
        var redis = services.GetRequiredService<IConnectionMultiplexer>();

        while (!redis.IsConnected)
            await Task.Delay(ConnectionCheckInterval, stoppingToken);

        try
        {
            var subscriber = redis.GetSubscriber();

            // Once is enough: StackExchange.Redis subscribes again by itself after a reconnect.
            await subscriber.SubscribeAsync(RedisChannel.Literal(settings.Value.RedisChannel), (_, message) => Push(message));
        }
        catch (Exception ex)
        {
            logger.LogNotificationSubscriptionFailed(ex);
        }
    }

    private void Push(RedisValue value)
    {
        try
        {
            var message = JsonSerializer.Deserialize<NotificationMessage>(value.ToString(), JsonSerializerOptions.Web);

            streams.Push(message.Recipient, new SseItem<string>(message.Data.GetRawText(), message.Type));
        }
        catch (Exception ex)
        {
            logger.LogReceivedNotificationFailed(ex);
        }
    }
}