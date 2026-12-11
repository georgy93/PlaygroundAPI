namespace Playground.API.Controllers;

using MediatR;
using System.Net.Mime;

// [ApiController] returns a 400 ValidationProblemDetails automatically when model binding fails (e.g. malformed JSON),
// the same shape GlobalExceptionHandler uses for FluentValidation errors.
[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ProblemDetails))]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public abstract class BaseController : ControllerBase
{
    protected IMediator Mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();
}
