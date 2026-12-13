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

    private const string GlobalPolicyName = "global";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddCustomRateLimiting(IConfiguration configuration)
        {
            var section = configuration.GetSection(RateLimitingSettings.SectionName);
            var store = section.Get<RateLimitingSettings>()?.Store ?? RateLimitStore.Redis;

            services
                .AddOptions<RateLimitingSettings>()
                .Bind(section)
                .Validate(settings => settings.GlobalPerIp.IsValid && settings.OrdersRead.IsValid,
                          $"{RateLimitingSettings.SectionName}:{nameof(RateLimitingSettings.GlobalPerIp)} and :{nameof(RateLimitingSettings.OrdersRead)} need a positive PermitLimit and Window.")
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

                // Checked before the endpoint's own policy, on every endpoint that doesn't opt out with [DisableRateLimiting].
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                    GetFixedWindowPartition(httpContext, GlobalPolicyName, $"ip:{GetClientAddress(httpContext)}", settings => settings.GlobalPerIp));

                options.AddPolicy(RateLimitPolicies.OrdersRead, httpContext =>
                    httpContext.User.FindFirst(UserIdClaimType)?.Value is { } userId
                        ? GetFixedWindowPartition(httpContext, RateLimitPolicies.OrdersRead, $"user:{userId}", settings => settings.OrdersRead)
                        // Only the global limit applies to anonymous requests; authorization turns them away next.
                        : RateLimitPartition.GetNoLimiter(string.Empty));
            });
        }
    }

    private static RateLimitPartition<string> GetFixedWindowPartition(
        HttpContext httpContext, string policyName, string partitionKey, Func<RateLimitingSettings, FixedWindowSettings> selectWindow)
    {
        var services = httpContext.RequestServices;
        var settings = services.GetRequiredService<IOptions<RateLimitingSettings>>().Value;
        var window = selectWindow(settings);

        return RateLimitPartition.Get(partitionKey, key => new FixedWindowCounterRateLimiter(
            services.GetRequiredService<IFixedWindowCounter>(),
            new FixedWindowRule(policyName, $"{settings.KeyPrefix}:ratelimit:{policyName}:{key}", window.PermitLimit, window.Window),
            services.GetRequiredService<IHttpContextAccessor>(),
            services.GetRequiredService<ILogger<FixedWindowCounterRateLimiter>>()));
    }

    // Behind a reverse proxy this is the proxy's address, shared by every client, unless forwarded headers are set up.
    private static string GetClientAddress(HttpContext httpContext) => httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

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
