namespace Playground.UnitTests.Infrastructure;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Playground.Application.Common.Metrics;
using Playground.Infrastructure.Observability;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Threading.Tasks;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

public sealed class CacheMetricsTests : IDisposable
{
    private const string Tag = "orders";

    private readonly MemoryDistributedCache _l2 = new(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly ConcurrentQueue<(string Result, long Reads)> _counted = new();
    private readonly MeterListener _listener = new();

    public CacheMetricsTests()
    {
        _listener.SetMeasurementEventCallback<long>((_, reads, tags, _) => _counted.Enqueue(((string)tags[0].Value, reads)));
        _listener.EnableMeasurementEvents(PlaygroundMetrics.CacheReads);
    }

    private IEnumerable<string> Results => _counted.Select(counted => counted.Result);

    public void Dispose() => _listener.Dispose();

    [Fact]
    public async Task Every_Result_Is_Exported_As_Zero_Before_The_First_Read()
    {
        await new CacheMetrics().StartAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("l1_hit", 0), ("l2_hit", 0), ("miss", 0)], _counted);
    }

    [Fact]
    public async Task Each_Read_Is_Counted_Once_By_What_Served_It()
    {
        var firstInstance = NewInstance();
        var secondInstance = NewInstance();

        await ReadAsync(firstInstance);
        await ReadAsync(firstInstance);
        await ReadAsync(secondInstance);
        await ReadAsync(secondInstance);

        Assert.Equal(["miss", "l1_hit", "l2_hit", "l1_hit"], Results);
    }

    [Fact]
    public async Task An_Entry_Invalidated_By_Its_Tag_Is_A_Miss()
    {
        var instance = NewInstance();

        await ReadAsync(instance);
        await instance.RemoveByTagAsync(Tag, TestContext.Current.CancellationToken);
        await ReadAsync(instance);
        await ReadAsync(instance);

        Assert.Equal(["miss", "miss", "l1_hit"], Results);
    }

    [Fact]
    public async Task A_Read_Whose_Source_Fails_Is_A_Miss()
    {
        var instance = NewInstance();

        await Assert.ThrowsAsync<InvalidOperationException>(() => ReadAsync(instance, () => throw new InvalidOperationException()));

        Assert.Equal(["miss"], Results);
    }

    [Fact]
    public async Task Concurrent_Reads_Of_A_Missing_Entry_Are_One_Miss()
    {
        var instance = NewInstance();

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => ReadAsync(instance)));

        Assert.Equal(1, Results.Count(result => result == "miss"));
        Assert.Equal(9, Results.Count(result => result == "l1_hit"));
    }

    private static async Task ReadAsync(HybridCache cache, Func<string> source = null) => await cache.GetOrCreateAsync(
        "order:1",
        async _ =>
        {
            await Task.Yield();
            return source is null ? "order" : source();
        },
        tags: [Tag],
        cancellationToken: TestContext.Current.CancellationToken);

    private HybridCache NewInstance()
    {
        var services = new ServiceCollection();

        services
            .AddFusionCache()
            .WithOptions(options => options.EnableSyncEventHandlersExecution = true)
            .WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromMinutes(5))
            .WithSerializer(new FusionCacheSystemTextJsonSerializer())
            .WithDistributedCache(_l2)
            .WithPostSetup((_, cache) => new CacheMetrics().Observe(cache))
            .AsHybridCache();

        return services.BuildServiceProvider().GetRequiredService<HybridCache>();
    }
}
