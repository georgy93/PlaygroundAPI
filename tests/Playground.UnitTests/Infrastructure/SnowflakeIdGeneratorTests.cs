namespace Playground.UnitTests.Infrastructure;

using Microsoft.Extensions.Time.Testing;
using Playground.Infrastructure.IdGeneration;
using System.Collections.Concurrent;
using System.Threading.Tasks;

public class SnowflakeIdGeneratorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void A_New_Id_Holds_The_Current_Time_The_Datacenter_The_Machine_And_A_Sequence()
    {
        var generator = new SnowflakeIdGenerator(datacenterId: 9, machineId: 63, new FakeTimeProvider(Now));

        var (createdAt, datacenterId, machineId, sequence) = generator.NewId();

        Assert.Equal((Now, 9, 63, 0), (createdAt, datacenterId, machineId, sequence));
        Assert.Equal(1, generator.NewId().Sequence);
    }

    [Fact]
    public void The_Same_Machine_Id_In_Two_Datacenters_Gives_Different_Ids()
    {
        var time = new FakeTimeProvider(Now);
        var inFirstDatacenter = new SnowflakeIdGenerator(datacenterId: 3, machineId: 5, time);
        var inSecondDatacenter = new SnowflakeIdGenerator(datacenterId: 4, machineId: 5, time);

        var first = Enumerable.Range(0, SnowflakeId.MaxIdsPerMillisecond).Select(_ => inFirstDatacenter.NewId()).ToArray();
        var second = Enumerable.Range(0, SnowflakeId.MaxIdsPerMillisecond).Select(_ => inSecondDatacenter.NewId()).ToArray();

        Assert.Empty(first.Intersect(second));
    }

    [Fact]
    public async Task After_2500_Ids_In_One_Millisecond_It_Waits_For_The_Next_One()
    {
        var time = new FakeTimeProvider(Now);
        var generator = new SnowflakeIdGenerator(datacenterId: 1, machineId: 1, time);

        var sequences = Enumerable.Range(0, SnowflakeId.MaxIdsPerMillisecond)
            .Select(_ => generator.NewId())
            .Select(id => (id.CreatedAt, id.Sequence));

        Assert.Equal(Enumerable.Range(0, 2500).Select(sequence => (Now, sequence)), sequences);

        var next = Task.Run(generator.NewId, TestContext.Current.CancellationToken);
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.False(next.IsCompleted);

        time.Advance(TimeSpan.FromMilliseconds(1));
        var id = await next.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal((Now.AddMilliseconds(1), 0), (id.CreatedAt, id.Sequence));
    }

    [Fact]
    public void Ids_Keep_Increasing_At_Full_Speed()
    {
        var generator = new SnowflakeIdGenerator(datacenterId: 1, machineId: 1, TimeProvider.System);

        var ids = Enumerable.Range(0, 100_000).Select(_ => generator.NewId()).ToArray();

        Assert.All(ids.Zip(ids.Skip(1)), pair => Assert.True(pair.First < pair.Second));
        Assert.All(ids.CountBy(id => id.CreatedAt), perMs => Assert.InRange(perMs.Value, 1, 2500));
    }

    [Fact]
    public void Concurrent_Callers_Never_Get_The_Same_Id()
    {
        var generator = new SnowflakeIdGenerator(datacenterId: 1, machineId: 1, TimeProvider.System);
        var ids = new ConcurrentBag<SnowflakeId>();

        Parallel.For(0, 200_000, new ParallelOptions { MaxDegreeOfParallelism = 8 }, _ => ids.Add(generator.NewId()));

        Assert.Equal(200_000, ids.Distinct().Count());
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(10, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 64)]
    public void Only_10_Datacenters_With_64_Machines_Each_Are_Supported(int datacenterId, int machineId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SnowflakeIdGenerator(datacenterId, machineId, TimeProvider.System));
    }
}
