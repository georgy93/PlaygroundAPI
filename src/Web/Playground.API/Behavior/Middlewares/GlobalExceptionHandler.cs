namespace Playground.API.Behavior.Middlewares;

using Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

/// <summary>
/// Single place that turns exceptions into RFC 7807 ProblemDetails responses:
/// <list type="table">
/// <item>ValidationException  -> 400, ValidationProblemDetails with all errors grouped by property</item>
/// <item>BusinessException    -> its HttpStatusCode (422 by default, 404 for RecordNotFoundException)</item>
/// <item>DbUpdateConcurrencyException -> 409, another request changed the same aggregate in between (optimistic concurrency)</item>
/// <item>request aborted      -> 499, nothing written (the client is gone)</item>
/// <item>anything else        -> 500, no internal details (exception details only in Development, see AddProblemDetails)</item>
/// </list>
/// The body always carries a traceId (added by the ProblemDetails service) to correlate with the logs.
/// </summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}, but the response has already started.", httpContext.Request.Method, httpContext.Request.Path);

            return false;
        }

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {Method} {Path} was aborted by the client.", httpContext.Request.Method, httpContext.Request.Path);

            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;

            return true;
        }

        var problemDetails = exception switch
        {
            ValidationException validationException => CreateValidationProblemDetails(validationException),
            BusinessException businessException => CreateBusinessProblemDetails(httpContext, businessException),
            DbUpdateConcurrencyException => CreateConcurrencyConflictProblemDetails(httpContext),
            _ => CreateUnexpectedProblemDetails(httpContext, exception)
        };

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }
    
    private static HttpValidationProblemDetails CreateValidationProblemDetails(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(error => ToCamelCasePath(error.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray());

        return new HttpValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred."
        };
    }

    private ProblemDetails CreateBusinessProblemDetails(HttpContext httpContext, BusinessException exception)
    {
        logger.LogWarning("{ExceptionType} on {Method} {Path}: {Message}", exception.GetType().Name, httpContext.Request.Method, httpContext.Request.Path, exception.Message);

        return new ProblemDetails
        {
            Status = exception.HttpStatusCode,
            Detail = exception.Message
        };
    }

    // Optimistic concurrency: the aggregate's VersionId changed since it was loaded, i.e. another request (possibly on
    // another API instance) saved it in between. Nothing was overwritten; the client should reload and retry.
    private ProblemDetails CreateConcurrencyConflictProblemDetails(HttpContext httpContext)
    {
        logger.LogWarning("Concurrency conflict on {Method} {Path}: the data was modified by another request.", httpContext.Request.Method, httpContext.Request.Path);

        return new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Detail = "The resource was modified by another request. Reload it and try again."
        };
    }

    private ProblemDetails CreateUnexpectedProblemDetails(HttpContext httpContext, Exception exception)
    {
        logger.LogError(exception, "Unhandled exception on {Method} {Path}.", httpContext.Request.Method, httpContext.Request.Path);

        return new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred."
        };
    }

    // "ShippingAddress.City" -> "shippingAddress.city", "OrderItems[0].Units" -> "orderItems[0].units":
    // matches the camelCase JSON the client sent (and the keys [ApiController] model-binding errors use).
    private static string ToCamelCasePath(string propertyName) => string.Join('.',
        propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
