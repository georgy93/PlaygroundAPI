namespace Playground.Infrastructure.RateLimiting;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Threading.RateLimiting;

internal static class RateLimitingSetup
{
    private const string UserIdClaimType = "id";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddCustomRateLimiting(IConfiguration configuration)
        {
            var section = configuration.GetSection(RateLimitingSettings.SectionName);
            var store = section.Get<RateLimitingSettings>()?.Store ?? RateLimitStore.Redis;

            services
                .AddOptions<RateLimitingSettings>()
                .Bind(section)
                .Validate(settings => settings.OrdersRead.PermitLimit > 0 && settings.OrdersRead.Window > TimeSpan.Zero,
                          $"{RateLimitingSettings.SectionName}:{nameof(RateLimitingSettings.OrdersRead)} needs a positive permit limit and window.")
                .ValidateOnStart();

            services.AddHttpContextAccessor();

            _ = store switch
            {
                RateLimitStore.Redis => services.AddSingleton<IFixedWindowCounter, RedisFixedWindowCounter>(),
                RateLimitStore.InMemory => services.AddSingleton<IFixedWindowCounter, InMemoryFixedWindowCounter>(),
                _ => throw new InvalidOperationException($"Unknown rate limiting store '{store}'.")
            };

            return services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = WriteRejectionAsync;

                options.AddPolicy(RateLimitPolicies.OrdersRead, httpContext => GetFixedWindowPartition(httpContext, RateLimitPolicies.OrdersRead, settings => settings.OrdersRead));
            });
        }
    }

    private static RateLimitPartition<string> GetFixedWindowPartition(HttpContext httpContext, string policyName, Func<RateLimitingSettings, FixedWindowSettings> selectWindow)
    {
        var services = httpContext.RequestServices;
        var settings = services.GetRequiredService<IOptions<RateLimitingSettings>>().Value;
        var window = selectWindow(settings);

        return RateLimitPartition.Get(GetPartitionKey(httpContext), key => new FixedWindowCounterRateLimiter(
            services.GetRequiredService<IFixedWindowCounter>(),
            $"{settings.KeyPrefix}:ratelimit:{policyName}:{key}",
            policyName,
            window.PermitLimit,
            window.Window,
            services.GetRequiredService<IHttpContextAccessor>(),
            services.GetRequiredService<ILogger<FixedWindowCounterRateLimiter>>()));
    }

    private static string GetPartitionKey(HttpContext httpContext) =>
        httpContext.User.FindFirst(UserIdClaimType)?.Value is { } userId
            ? $"user:{userId}"
            : $"ip:{httpContext.Connection.RemoteIpAddress}";

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            httpContext.Response.Headers.RetryAfter = RateLimitHeaders.ToSeconds(retryAfter).ToString(CultureInfo.InvariantCulture);

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests.",
                Detail = "The rate limit for this endpoint was exceeded. Retry after the number of seconds in the Retry-After header."
            }
        });
    }
}
