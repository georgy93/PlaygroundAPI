namespace Playground.Domain.Exceptions;

using Microsoft.AspNetCore.Http;

/// <summary>
/// A business rule was violated: the request is well-formed but cannot be processed in the current state.
/// That is a client error, so the default is 422 Unprocessable Entity, not 500. Override for more specific codes.
/// </summary>
public abstract class BusinessException(string message) : ApplicationException(message)
{
    public virtual int HttpStatusCode => StatusCodes.Status422UnprocessableEntity;
}
