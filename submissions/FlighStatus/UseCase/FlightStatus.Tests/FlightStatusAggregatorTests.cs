using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;
using FlightStatus.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>Covers the provider-selection and graceful-failure rules (spec.md section 6 and 10).</summary>
public class FlightStatusAggregatorTests
{
    private static readonly DateOnly Date = new(2026, 6, 14);

    private static FlightStatusAggregator Build(params IFlightStatusProvider[] providers) =>
        new(providers, NullLogger<FlightStatusAggregator>.Instance);

    private static ProviderFlightStatus Result(string provider, UnifiedFlightStatus status, DateTimeOffset updated) => new()
    {
        Provider = provider,
        FlightNumber = "SK100",
        Date = Date,
        Status = status,
        LastUpdatedUtc = updated
    };

    [Fact]
    public async Task When_both_respond_the_later_timestamp_wins()
    {
        var older = new FakeProvider("AeroTrack", Result("AeroTrack", UnifiedFlightStatus.Delayed, new DateTimeOffset(2026, 6, 14, 9, 0, 0, TimeSpan.Zero)));
        var newer = new FakeProvider("QuickFlight", Result("QuickFlight", UnifiedFlightStatus.OnTime, new DateTimeOffset(2026, 6, 14, 9, 30, 0, TimeSpan.Zero)));

        var result = await Build(older, newer).GetFlightStatusAsync("SK100", Date);

        Assert.Equal("QuickFlight", result.Source);
        Assert.Equal(UnifiedFlightStatus.OnTime, result.Status);
    }

    [Fact]
    public async Task When_only_one_responds_that_result_is_used()
    {
        var responding = new FakeProvider("AeroTrack", Result("AeroTrack", UnifiedFlightStatus.Cancelled, DateTimeOffset.UtcNow));
        var silent = new FakeProvider("QuickFlight", null);

        var result = await Build(responding, silent).GetFlightStatusAsync("SK100", Date);

        Assert.Equal("AeroTrack", result.Source);
        Assert.Equal(UnifiedFlightStatus.Cancelled, result.Status);
    }

    [Fact]
    public async Task When_no_provider_responds_result_is_Unknown_with_message()
    {
        var a = new FakeProvider("AeroTrack", null);
        var b = new FakeProvider("QuickFlight", null);

        var result = await Build(a, b).GetFlightStatusAsync("SK700", Date);

        Assert.Equal(UnifiedFlightStatus.Unknown, result.Status);
        Assert.Null(result.Source);
        Assert.Contains("SK700", result.Message);
    }

    [Fact]
    public async Task A_throwing_provider_is_skipped_and_the_other_result_is_used()
    {
        var failing = new ThrowingProvider("AeroTrack");
        var working = new FakeProvider("QuickFlight", Result("QuickFlight", UnifiedFlightStatus.OnTime, DateTimeOffset.UtcNow));

        var result = await Build(failing, working).GetFlightStatusAsync("SK999", Date);

        Assert.Equal("QuickFlight", result.Source);
        Assert.Equal(UnifiedFlightStatus.OnTime, result.Status);
    }

    [Fact]
    public async Task When_all_providers_throw_result_is_Unknown()
    {
        var a = new ThrowingProvider("AeroTrack");
        var b = new ThrowingProvider("QuickFlight");

        var result = await Build(a, b).GetFlightStatusAsync("SK999", Date);

        Assert.Equal(UnifiedFlightStatus.Unknown, result.Status);
        Assert.Null(result.Source);
    }

    private sealed class FakeProvider : IFlightStatusProvider
    {
        private readonly ProviderFlightStatus? _result;
        public FakeProvider(string name, ProviderFlightStatus? result)
        {
            ProviderName = name;
            _result = result;
        }
        public string ProviderName { get; }
        public Task<ProviderFlightStatus?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken cancellationToken = default)
            => Task.FromResult(_result);
    }

    private sealed class ThrowingProvider : IFlightStatusProvider
    {
        public ThrowingProvider(string name) => ProviderName = name;
        public string ProviderName { get; }
        public Task<ProviderFlightStatus?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("simulated failure");
    }
}
