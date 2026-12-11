namespace Playground.API.Logging;

internal static partial class ApiLog
{
    [LoggerMessage(LogLevel.Error, "Unhandled exception for {Method} {Path}, but the response has already started.")]
    public static partial void LogUnhandledExceptionAfterResponseStarted(this ILogger logger, Exception exception, string method, PathString path);

    [LoggerMessage(LogLevel.Information, "Request {Method} {Path} was aborted by the client.")]
    public static partial void LogRequestAborted(this ILogger logger, string method, PathString path);

    [LoggerMessage(LogLevel.Warning, "{ExceptionType} on {Method} {Path}: {Message}")]
    public static partial void LogHandledException(this ILogger logger, string exceptionType, string method, PathString path, string message);

    [LoggerMessage(LogLevel.Warning, "Concurrency conflict on {Method} {Path}: the data was modified by another request.")]
    public static partial void LogConcurrencyConflict(this ILogger logger, string method, PathString path);

    [LoggerMessage(LogLevel.Error, "Unhandled exception on {Method} {Path}.")]
    public static partial void LogUnhandledException(this ILogger logger, Exception exception, string method, PathString path);
}
