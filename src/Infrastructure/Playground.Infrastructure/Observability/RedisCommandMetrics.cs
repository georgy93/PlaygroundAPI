namespace Playground.Infrastructure.Observability;

using Application.Common.Metrics;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis.Profiling;
using System.Diagnostics;

/// <summary>
/// Records how long each Redis command took, for everything on the shared connection: cache, backplane, locks, token blocklist and rate limiting.
/// StackExchange.Redis has no metrics of its own; its profiler adds every completed command to a session, which this drains.
/// </summary>
internal sealed class RedisCommandMetrics : BackgroundService
{
    private static readonly TimeSpan DrainInterval = TimeSpan.FromSeconds(1);

    private readonly ProfilingSession _session = new();

    public ProfilingSession GetSession() => _session;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(DrainInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var command in _session.FinishProfiling())
            {
                PlaygroundMetrics.RedisCommandDuration.Record(command.ElapsedTime.TotalSeconds, new TagList
                {
                    { "db.system.name", "redis" },
                    { "db.operation.name", command.Command }
                });
            }
        }
    }
}
