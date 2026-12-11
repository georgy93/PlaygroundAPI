namespace Playground.Application.Common;

using Metrics;
using System.Diagnostics;

internal sealed class MetricsBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var startTimestamp = Stopwatch.GetTimestamp();
        Exception error = null;

        try
        {
            return await next(cancellationToken);
        }
        catch (Exception ex)
        {
            error = ex;
            throw;
        }
        finally
        {
            var tags = PlaygroundMetrics.Outcome(error);
            tags.Add("request", RequestName);

            PlaygroundMetrics.RequestDuration.Record(Stopwatch.GetElapsedTime(startTimestamp).TotalSeconds, tags);
        }
    }
}
