using FlightStatus.Api.Models;
using FlightStatus.Api.Normalization;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>Covers the shared 15-minute delay rule (spec.md section 2 and 10).</summary>
public class StatusNormalizerTests
{
    private static readonly DateTimeOffset SchedDep = new(2026, 6, 14, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset SchedArr = new(2026, 6, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Exactly_15_minutes_is_OnTime()
    {
        var status = StatusNormalizer.ClassifyByDelay(
            SchedDep, SchedDep.AddMinutes(15),
            SchedArr, SchedArr.AddMinutes(15));

        Assert.Equal(UnifiedFlightStatus.OnTime, status);
    }

    [Fact]
    public void Sixteen_minutes_is_Delayed()
    {
        var status = StatusNormalizer.ClassifyByDelay(
            SchedDep, SchedDep.AddMinutes(16),
            SchedArr, SchedArr.AddMinutes(5));

        Assert.Equal(UnifiedFlightStatus.Delayed, status);
    }

    [Fact]
    public void Worst_leg_decides_delay()
    {
        // Departure on time, arrival badly delayed => Delayed.
        var status = StatusNormalizer.ClassifyByDelay(
            SchedDep, SchedDep.AddMinutes(2),
            SchedArr, SchedArr.AddMinutes(40));

        Assert.Equal(UnifiedFlightStatus.Delayed, status);
    }

    [Fact]
    public void Early_arrival_is_OnTime()
    {
        var status = StatusNormalizer.ClassifyByDelay(
            SchedDep, SchedDep.AddMinutes(-5),
            SchedArr, SchedArr.AddMinutes(-10));

        Assert.Equal(UnifiedFlightStatus.OnTime, status);
    }

    [Fact]
    public void No_time_data_is_Unknown()
    {
        var status = StatusNormalizer.ClassifyByDelay(null, null, null, null);

        Assert.Equal(UnifiedFlightStatus.Unknown, status);
    }

    [Fact]
    public void Threshold_constant_is_15()
    {
        Assert.Equal(15, StatusNormalizer.OnTimeThresholdMinutes);
    }
}
