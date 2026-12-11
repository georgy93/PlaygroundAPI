namespace Playground.Domain.Exceptions;

public sealed class CardExpiredException(DateTime expirationDate) : BusinessException($"Card has expired at {expirationDate}")
{ }