namespace Playground.Infrastructure.IdGeneration;

using Application.Interfaces;
using Domain.ValueObjects;

public sealed class SnowflakeIdGenerator : IIdGenerator
{
    private readonly Lock _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly int _datacenterId;
    private readonly int _machineId;
    private readonly long _startMs;
    private readonly long _startTimestamp;

    private long _lastMs = -1;
    private int _sequence;

    public SnowflakeIdGenerator(int datacenterId, int machineId, TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(datacenterId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(datacenterId, SnowflakeId.MaxDatacenters);
        ArgumentOutOfRangeException.ThrowIfNegative(machineId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(machineId, SnowflakeId.MaxMachinesPerDatacenter);

        _datacenterId = datacenterId;
        _machineId = machineId;
        _timeProvider = timeProvider;
        _startMs = (long)(timeProvider.GetUtcNow() - SnowflakeId.Epoch).TotalMilliseconds;
        _startTimestamp = timeProvider.GetTimestamp();

        if (_startMs < 0)
            throw new InvalidOperationException($"The clock is set before {SnowflakeId.Epoch:O}.");
    }

    public SnowflakeId NewId()
    {
        lock (_gate)
        {
            var now = CurrentMs();

            if (now > _lastMs)
            {
                _lastMs = now;
                _sequence = 0;
            }
            else if (++_sequence == SnowflakeId.MaxIdsPerMillisecond)
            {
                _lastMs = WaitUntilAfter(_lastMs);
                _sequence = 0;
            }

            return SnowflakeId.Create(_lastMs, _datacenterId, _machineId, _sequence);
        }
    }

    // Wall-clock time at start plus a monotonic elapsed time, so the clock being set back (e.g. by NTP) can't repeat ids.
    private long CurrentMs() => _startMs + (long)_timeProvider.GetElapsedTime(_startTimestamp).TotalMilliseconds;

    private long WaitUntilAfter(long ms)
    {
        var spinner = new SpinWait();
        long now;

        while ((now = CurrentMs()) <= ms)
            spinner.SpinOnce(sleep1Threshold: -1);

        return now;
    }
}
