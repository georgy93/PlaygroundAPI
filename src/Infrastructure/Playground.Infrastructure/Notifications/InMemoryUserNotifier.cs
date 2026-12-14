namespace Playground.Infrastructure.Notifications;

using Application.Interfaces;
using System.Net.ServerSentEvents;
using System.Text.Json;

internal sealed class InMemoryUserNotifier(NotificationStreams streams) : IUserNotifier
{
    public Task NotifyAsync<T>(string userEmail, string type, T payload, CancellationToken cancellationToken)
    {
        streams.Push(userEmail, new SseItem<string>(JsonSerializer.Serialize(payload, JsonSerializerOptions.Web), type));

        return Task.CompletedTask;
    }
}