namespace Playground.Application.Common.Integration;

using System.Text.Json.Serialization;

public record IntegrationEvent
{
    public IntegrationEvent()
    {
        Id = Guid.NewGuid();
        CreationDate = DateTime.UtcNow;
    }

    // System.Text.Json binds constructor parameters to properties by name (case-insensitive),
    // so the parameter names must match the property names.
    [JsonConstructor]
    public IntegrationEvent(Guid id, DateTime creationDate)
    {
        Id = id;
        CreationDate = creationDate;
    }

    // [JsonInclude] lets System.Text.Json set the private init accessor when deserializing derived events.
    [JsonInclude]
    public Guid Id { get; private init; }

    [JsonInclude]
    public DateTime CreationDate { get; private init; }
}