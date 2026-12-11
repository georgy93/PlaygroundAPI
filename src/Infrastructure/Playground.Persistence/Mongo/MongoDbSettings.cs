namespace Playground.Persistence.Mongo;

internal sealed class MongoDbSettings
{
    public string DatabaseName { get; init; }

    public bool SubscribeToEvents { get; init; }
}