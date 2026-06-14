using FlightStatus.Api.Models;
using FlightStatus.Api.Providers.AeroTrack;
using FlightStatus.Api.Providers.QuickFlight;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>Verifies each provider maps its own vocabulary to the unified status correctly.</summary>
public class ProviderNormalisationTests
{
    private static readonly DateOnly Date = new(2026, 6, 14);

    private static AeroTrackProvider AeroTrack() => new(NullLogger<AeroTrackProvider>.Instance);
    private static QuickFlightProvider QuickFlight() => new(NullLogger<QuickFlightProvider>.Instance);

    [Theory]
    [InlineData("SK100", UnifiedFlightStatus.OnTime)]
    [InlineData("SK200", UnifiedFlightStatus.Delayed)]
    [InlineData("SK300", UnifiedFlightStatus.Cancelled)]
    [InlineData("SK400", UnifiedFlightStatus.Diverted)]
    public async Task AeroTrack_maps_vocabulary(string flight, UnifiedFlightStatus expected)
    {
        var result = await AeroTrack().GetStatusAsync(flight, Date);

        Assert.NotNull(result);
        Assert.Equal(expected, result!.Status);
        Assert.Equal("AeroTrack", result.Provider);
    }

    [Fact]
    public async Task AeroTrack_includes_detail_fields_when_delayed()
    {
        var result = await AeroTrack().GetStatusAsync("SK200", Date);

        Assert.NotNull(result);
        Assert.Equal("A", result!.Terminal);
        Assert.Equal("A7", result.Gate);
        Assert.Equal("Late inbound aircraft", result.DelayReason);
    }

    [Fact]
    public async Task AeroTrack_returns_null_for_unknown_flight()
    {
        var result = await AeroTrack().GetStatusAsync("ZZ000", Date);

        Assert.Null(result);
    }

    [Fact]
    public async Task AeroTrack_throws_for_simulated_failure_flight()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => AeroTrack().GetStatusAsync("SK999", Date));
    }

    [Theory]
    [InlineData("SK100", UnifiedFlightStatus.OnTime)]
    [InlineData("SK200", UnifiedFlightStatus.Delayed)]
    [InlineData("SK300", UnifiedFlightStatus.Cancelled)]
    [InlineData("SK400", UnifiedFlightStatus.Diverted)]
    public async Task QuickFlight_maps_vocabulary(string flight, UnifiedFlightStatus expected)
    {
        var result = await QuickFlight().GetStatusAsync(flight, Date);

        Assert.NotNull(result);
        Assert.Equal(expected, result!.Status);
        Assert.Equal("QuickFlight", result.Provider);
    }

    [Fact]
    public async Task QuickFlight_never_supplies_aerotrack_only_fields()
    {
        var result = await QuickFlight().GetStatusAsync("SK100", Date);

        Assert.NotNull(result);
        Assert.Null(result!.Terminal);
        Assert.Null(result.Gate);
        Assert.Null(result.DelayReason);
        Assert.Null(result.ActualDepartureUtc);
        Assert.Null(result.ActualArrivalUtc);
    }

    [Fact]
    public async Task QuickFlight_returns_null_for_unknown_flight()
    {
        var result = await QuickFlight().GetStatusAsync("ZZ000", Date);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("sk100")]
    [InlineData(" SK100 ")]
    public async Task Flight_number_is_normalised(string flight)
    {
        var result = await AeroTrack().GetStatusAsync(flight, Date);

        Assert.NotNull(result);
        Assert.Equal("SK100", result!.FlightNumber);
    }
}
