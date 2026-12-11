namespace Playground.API.Behavior.Middlewares;

using Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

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

    // "OrderItems[0].Units" -> "orderItems[0].units", matching the JSON the client sent.
    private static string ToCamelCasePath(string propertyName) => string.Join('.',
        propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
