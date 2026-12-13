namespace Playground.Infrastructure.Messaging.Rest.DelegatingHandlers;

using Application.Common.Metrics;
using System.Diagnostics;
using System.Net.Http;

/// <summary>
/// Times each request as the gateway's caller sees it. It sits outside the retry and circuit breaker handlers, so retries are included,
/// where System.Net.Http's own http.client.request.duration times every attempt separately.
/// </summary>
internal sealed class RequestStatisticsBehavior : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var startTimestamp = Stopwatch.GetTimestamp();
        HttpResponseMessage response = null;
        Exception error = null;

        try
        {
            response = await base.SendAsync(request, cancellationToken);
            
            return response;
        }
        catch (Exception ex)
        {
            error = ex;
            throw;
        }
        finally
        {
            var tags = new TagList
            {
                { "http.request.method", request.Method.Method },
                { "server.address", request.RequestUri?.Host },
                { "outcome", response?.IsSuccessStatusCode == true ? "success" : "failure" }
            };

            if (response is not null)
                tags.Add("http.response.status_code", (int)response.StatusCode);

            if (error is not null)
                tags.Add("error.type", error.GetType().Name);

            PlaygroundMetrics.OutgoingRequestDuration.Record(Stopwatch.GetElapsedTime(startTimestamp).TotalSeconds, tags);
        }
    }
}
