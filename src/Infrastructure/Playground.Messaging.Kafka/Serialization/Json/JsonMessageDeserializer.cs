namespace Playground.Messaging.Kafka.Serialization.Json;

using System.Text;
using System.Text.Json;

public sealed class JsonMessageDeserializer<T> : IDeserializer<T>
{
    public T Deserialize(ReadOnlySpan<byte> data, bool isNull, SerializationContext context) => isNull
        ? default
        : JsonSerializer.Deserialize<T>(Encoding.UTF8.GetString(data));
}