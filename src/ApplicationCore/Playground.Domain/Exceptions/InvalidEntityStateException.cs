namespace Playground.Domain.Exceptions;

public sealed class InvalidEntityStateException(object entity, string message) : Exception($"Entity {entity.GetType().Name} state change rejected, {message}")
{ }