namespace Playground.API.Behavior.Middlewares;

using Domain.Exceptions;
using DTOs;
using Microsoft.AspNetCore.Diagnostics;
using System.Threading;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (!CanHandleException(httpContext))
            return false;

        if (exception is BusinessException businessEx)
            await HandleBusinessExceptionAsync(httpContext, businessEx, cancellationToken);
        else
            await HandleExceptionAsync(httpContext, exception, cancellationToken);

        return true;
    }

    private bool CanHandleException(HttpContext context)
    {
        if (context.Response.HasStarted)
        {
            logger.LogWarning("Cannot handle error. The response has already started.");

            return false;
        }

        return true;
    }

    private async Task HandleBusinessExceptionAsync(HttpContext httpContext, BusinessException businessException, CancellationToken cancellationToken)
    {
        var logData = new { httpContext.Request.Path, Error = businessException.ToString() };

        logger.LogError(businessException, "{Exception}", logData);

        var errorResponse = CreateErrorResponse(businessException);

        httpContext.Response.StatusCode = businessException.HttpStatusCode;

        await httpContext.Response.WriteAsJsonAsync(errorResponse, cancellationToken);
    }

    private async Task HandleExceptionAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "{Path}", httpContext.Request.Path);

        var errorResponse = CreateDefaultErrorResponse(exception);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(errorResponse, cancellationToken);
    }

    private ErrorResponse CreateErrorResponse(BusinessException businessException) => new()
    {
        //ErrorCode = businessException.ErrorCode,
        //Description = businessException.Message
    };

    private ErrorResponse CreateDefaultErrorResponse(Exception exception) => new()
    {
        ErrorCode = "InternalServerError",
        Description = "InternalServerError"
    };
}