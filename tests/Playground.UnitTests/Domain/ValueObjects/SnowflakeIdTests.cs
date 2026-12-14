namespace Playground.UnitTests.Domain.ValueObjects;

using System.Text.Json;

public class SnowflakeIdTests
{
    [Fact]
    public void The_Parts_Are_Packed_Side_By_Side()
    {
        long id = SnowflakeId.Create(millisecondsSinceEpoch: 2, datacenterId: 3, machineId: 5, sequence: 7);

        Assert.Equal(0b10_0011_000101_000000000111L, id);
    }

    [Fact]
    public void Each_Part_Is_Read_Back_Even_At_Its_Largest()
    {
        const long maxMilliseconds = (1L << 41) - 1;

        var (createdAt, datacenterId, machineId, sequence) = SnowflakeId.Create(maxMilliseconds, 9, 63, 2499);

        Assert.Equal((SnowflakeId.Epoch.AddMilliseconds(maxMilliseconds), 9, 63, 2499), (createdAt, datacenterId, machineId, sequence));
    }

    [Theory]
    [InlineData(-1L, 0, 0, 0)]
    [InlineData(1L << 41, 0, 0, 0)]
    [InlineData(0L, -1, 0, 0)]
    [InlineData(0L, 10, 0, 0)]
    [InlineData(0L, 0, -1, 0)]
    [InlineData(0L, 0, 64, 0)]
    [InlineData(0L, 0, 0, -1)]
    [InlineData(0L, 0, 0, 2500)]
    public void A_Part_Outside_Its_Range_Is_Rejected(long millisecondsSinceEpoch, int datacenterId, int machineId, int sequence)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SnowflakeId.Create(millisecondsSinceEpoch, datacenterId, machineId, sequence));
    }

    [Fact]
    public void Ids_Sort_By_Creation_Time()
    {
        var earlier = SnowflakeId.Create(1, datacenterId: 9, machineId: 63, sequence: 2499);
        var later = SnowflakeId.Create(2, datacenterId: 0, machineId: 0, sequence: 0);

        Assert.Equal([earlier, later], new[] { later, earlier }.Order());
    }

    [Fact]
    public void It_Is_Written_As_A_Plain_Number()
    {
        var id = new SnowflakeId(9_195_527);

        Assert.Equal("9195527", id.ToString());
        Assert.Equal("9195527", JsonSerializer.Serialize(id));
        Assert.Equal(id, JsonSerializer.Deserialize<SnowflakeId>("9195527"));
    }
}
