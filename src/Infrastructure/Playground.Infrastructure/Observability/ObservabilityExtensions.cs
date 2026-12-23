namespace Playground.Infrastructure.Observability;

using Application.Common.Metrics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

internal static class ObservabilityExtensions
{
    private static readonly string[] BuiltInMeters =
    [
        "Microsoft.AspNetCore.Hosting",
        "Microsoft.AspNetCore.Server.Kestrel",
        "Microsoft.AspNetCore.Diagnostics",
        "Microsoft.AspNetCore.RateLimiting",
        "Microsoft.EntityFrameworkCore",
        "System.Net.Http",
        "System.Runtime"
    ];

    extension(IServiceCollection services)
    {
        public IServiceCollection AddMetrics(IConfiguration configuration)
        {
            var settings = configuration.GetSection(nameof(OpenTelemetrySettings)).Get<OpenTelemetrySettings>() ?? new OpenTelemetrySettings();

            if (settings.OtlpMetricsEndpoint is null)
                return services;

            services
                .AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(settings.ServiceName, serviceInstanceId: Environment.MachineName))
                .WithMetrics(metrics => metrics
                    .AddMeter([.. BuiltInMeters, PlaygroundMetrics.MeterName])
                    .AddOtlpExporter((exporter, reader) =>
                    {
                        exporter.Endpoint = settings.OtlpMetricsEndpoint;
                        exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                        reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = (int)settings.MetricsExportInterval.TotalMilliseconds;
                    }));

            return services
                .AddSingleton<CacheMetrics>()
                .AddHostedService(sp => sp.GetRequiredService<CacheMetrics>())
                .AddSingleton<RedisCommandMetrics>()
                .AddHostedService(sp => sp.GetRequiredService<RedisCommandMetrics>());
        }
    }
}
