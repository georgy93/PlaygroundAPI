namespace Playground.Infrastructure.Notifications;

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

/// <summary>The server-sent event streams open on this instance, by user email.</summary>
public sealed class NotificationStreams
{
    private const int BufferSize = 100;

    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(30);

    private static readonly SseItem<string> Connected = new("{}", "connected");

    // Clients raise no event for it, as it has no data; it only keeps proxies from closing an idle connection.
    private static readonly SseItem<string> Heartbeat = new(string.Empty, "heartbeat");

    private readonly ConcurrentDictionary<string, ImmutableArray<ChannelWriter<SseItem<string>>>> _streams = new(StringComparer.OrdinalIgnoreCase);

    public async IAsyncEnumerable<SseItem<string>> OpenAsync(string userEmail, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // A client that can't keep up loses its oldest notifications instead of holding up anyone else's.
        var channel = Channel.CreateBounded<SseItem<string>>(new BoundedChannelOptions(BufferSize)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });

        _streams.AddOrUpdate(userEmail, static (_, writer) => [writer], static (_, writers, writer) => writers.Add(writer), channel.Writer);

        try
        {
            using var heartbeat = new Timer(_ => channel.Writer.TryWrite(Heartbeat), null, HeartbeatInterval, HeartbeatInterval);

            yield return Connected;

            while (await WaitToReadAsync(channel.Reader, cancellationToken))
            {
                while (channel.Reader.TryRead(out var item))
                    yield return item;
            }
        }
        finally
        {
            Remove(userEmail, channel.Writer);
        }
    }

    internal void Push(string userEmail, SseItem<string> item)
    {
        if (!_streams.TryGetValue(userEmail, out var writers))
            return;

        foreach (var writer in writers)
            writer.TryWrite(item);
    }

    // The client closing the stream is how it normally ends, not an error.
    private static async ValueTask<bool> WaitToReadAsync(ChannelReader<SseItem<string>> reader, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.WaitToReadAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private void Remove(string userEmail, ChannelWriter<SseItem<string>> writer)
    {
        while (_streams.TryGetValue(userEmail, out var writers))
        {
            var remaining = writers.Remove(writer);

            var replaced = remaining.IsEmpty
                ? _streams.TryRemove(KeyValuePair.Create(userEmail, writers))
                : _streams.TryUpdate(userEmail, remaining, writers);

            if (replaced)
                return;
        }
    }
}
