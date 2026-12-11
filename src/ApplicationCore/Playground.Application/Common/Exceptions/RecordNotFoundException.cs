namespace Playground.Application.Common.Exceptions;

using Domain.Exceptions;
using Microsoft.AspNetCore.Http;

public class RecordNotFoundException(long id) : BusinessException($"record with Id: {id} not found!")
{
    public override int HttpStatusCode => StatusCodes.Status404NotFound;
}
