using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers.QuickFlight;

/// <summary>
/// Deterministic stub for the QuickFlight provider. QuickFlight has no actual times, so its reported
/// status word is authoritative and is mapped directly to the unified enum (spec.md section 5.2).
/// </summary>
public sealed class QuickFlightProvider : IFlightStatusProvider
{
    public string ProviderName => "QuickFlight";

    private readonly ILogger<QuickFlightProvider> _logger;

    public QuickFlightProvider(ILogger<QuickFlightProvider> logger) => _logger = logger;

    public Task<ProviderFlightStatus?> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken = default)
    {
        var key = flightNumber.Trim().ToUpperInvariant();
        _logger.LogInformation("QuickFlight: looking up {FlightNumber} on {Date}", key, date);

        var raw = BuildStubResponse(key, date);
        if (raw is null)
        {
            _logger.LogInformation("QuickFlight: no data for {FlightNumber}", key);
            return Task.FromResult<ProviderFlightStatus?>(null);
        }

        var normalised = new ProviderFlightStatus
        {
            Provider = ProviderName,
            FlightNumber = key,
            Date = date,
            Status = MapStatus(raw.state),
            ScheduledDepartureUtc = raw.sched_dep,
            ScheduledArrivalUtc = raw.sched_arr,
            // QuickFlight never supplies these:
            ActualDepartureUtc = null,
            ActualArrivalUtc = null,
            Terminal = null,
            Gate = null,
            DelayReason = null,
            LastUpdatedUtc = raw.updated
        };

        return Task.FromResult<ProviderFlightStatus?>(normalised);
    }

    /// <summary>Maps QuickFlight's terse status word to the unified status.</summary>
    private static UnifiedFlightStatus MapStatus(string? state) =>
        state?.Trim().ToUpperInvariant() switch
        {
            "OK" or "ON_TIME" => UnifiedFlightStatus.OnTime,
            "LATE" or "DELAYED" => UnifiedFlightStatus.Delayed,
            "CXL" or "CANCELLED" => UnifiedFlightStatus.Cancelled,
            "DIV" or "DIVERTED" => UnifiedFlightStatus.Diverted,
            _ => UnifiedFlightStatus.Unknown
        };

    /// <summary>Hardcoded, deterministic fixtures (spec.md section 8).</summary>
    private static QuickFlightResponse? BuildStubResponse(string flightNumber, DateOnly date)
    {
        DateTimeOffset At(int hour, int minute) => new(date.Year, date.Month, date.Day, hour, minute, 0, TimeSpan.Zero);

        return flightNumber switch
        {
            // Updated 09:10 — later than AeroTrack's 09:00, so QuickFlight wins selection for SK100.
            "SK100" => new QuickFlightResponse
            {
                flight = flightNumber, state = "OK",
                sched_dep = At(8, 0), sched_arr = At(10, 0), updated = At(9, 10)
            },
            // Updated 09:00 — earlier than AeroTrack's 09:30, so AeroTrack wins selection for SK200.
            "SK200" => new QuickFlightResponse
            {
                flight = flightNumber, state = "LATE",
                sched_dep = At(8, 0), sched_arr = At(10, 0), updated = At(9, 0)
            },
            "SK300" => new QuickFlightResponse
            {
                flight = flightNumber, state = "CXL",
                sched_dep = At(8, 0), sched_arr = At(10, 0), updated = At(7, 50)
            },
            "SK400" => new QuickFlightResponse
            {
                flight = flightNumber, state = "DIV",
                sched_dep = At(8, 0), sched_arr = At(10, 0), updated = At(10, 15)
            },
            // QuickFlight-only response (AeroTrack returns null).
            "SK600" => new QuickFlightResponse
            {
                flight = flightNumber, state = "OK",
                sched_dep = At(15, 0), sched_arr = At(17, 0), updated = At(14, 45)
            },
            // AeroTrack throws for SK999; QuickFlight still answers so the result is served.
            "SK999" => new QuickFlightResponse
            {
                flight = flightNumber, state = "OK",
                sched_dep = At(6, 0), sched_arr = At(8, 0), updated = At(5, 30)
            },
            // SK500, SK700 and any unknown flight: QuickFlight has nothing.
            _ => null
        };
    }
}
