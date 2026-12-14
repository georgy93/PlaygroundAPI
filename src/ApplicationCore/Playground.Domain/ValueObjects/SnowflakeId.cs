namespace Playground.Domain.ValueObjects;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

// Layout: unused sign bit | 41 bits milliseconds since Epoch (lasts until 2095) | 4 bits datacenter | 6 bits machine | 12 bits sequence
[JsonConverter(typeof(SnowflakeIdJsonConverter))]
public readonly record struct SnowflakeId(long Value) : IComparable<SnowflakeId>
{
    public const int MaxIdsPerMillisecond = 2500;
    public const int MaxDatacenters = 10;
    public const int MaxMachinesPerDatacenter = 1 << MachineIdBits;

    private const int SequenceBits = 12; // the fewest bits that hold 0..2499
    private const int MachineIdBits = 6;
    private const int DatacenterIdBits = 4; // the fewest bits that hold 0..9
    private const int TimestampBits = 41;

    private const int MachineIdShift = SequenceBits;
    private const int DatacenterIdShift = MachineIdShift + MachineIdBits;
    private const int TimestampShift = DatacenterIdShift + DatacenterIdBits;

    private const long SequenceMask = (1 << SequenceBits) - 1;
    private const long MachineIdMask = (1 << MachineIdBits) - 1;
    private const long DatacenterIdMask = (1 << DatacenterIdBits) - 1;
    private const long MaxMillisecondsSinceEpoch = (1L << TimestampBits) - 1;

    public static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public DateTimeOffset CreatedAt => Epoch.AddMilliseconds(Value >> TimestampShift);

    public int DatacenterId => (int)(Value >> DatacenterIdShift & DatacenterIdMask);

    public int MachineId => (int)(Value >> MachineIdShift & MachineIdMask);

    public int Sequence => (int)(Value & SequenceMask);

    public static SnowflakeId Create(long millisecondsSinceEpoch, int datacenterId, int machineId, int sequence)
    {
        Guard.Against.OutOfRange(millisecondsSinceEpoch, nameof(millisecondsSinceEpoch), 0, MaxMillisecondsSinceEpoch);
        Guard.Against.OutOfRange(datacenterId, nameof(datacenterId), 0, MaxDatacenters - 1);
        Guard.Against.OutOfRange(machineId, nameof(machineId), 0, MaxMachinesPerDatacenter - 1);
        Guard.Against.OutOfRange(sequence, nameof(sequence), 0, MaxIdsPerMillisecond - 1);

        return new(millisecondsSinceEpoch << TimestampShift | (long)datacenterId << DatacenterIdShift | (long)machineId << MachineIdShift | (long)sequence);
    }

    public void Deconstruct(out DateTimeOffset createdAt, out int datacenterId, out int machineId, out int sequence)
        => (createdAt, datacenterId, machineId, sequence) = (CreatedAt, DatacenterId, MachineId, Sequence);

    public static implicit operator long(SnowflakeId id) => id.Value;

    public int CompareTo(SnowflakeId other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}

internal sealed class SnowflakeIdJsonConverter : JsonConverter<SnowflakeId>
{
    public override SnowflakeId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(reader.GetInt64());

    public override void Write(Utf8JsonWriter writer, SnowflakeId value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Value);
}
