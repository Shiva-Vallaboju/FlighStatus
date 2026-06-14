using FlightStatus.Api.Models;
using FlightStatus.Api.Normalization;

namespace FlightStatus.Api.Providers.AeroTrack;

/// <summary>
/// Deterministic stub for the AeroTrack provider. Returns a verbose payload and normalises it into the
/// unified model. No real API is called (ground rules). Stub data is documented in spec.md section 8.
/// </summary>
public sealed class AeroTrackProvider : IFlightStatusProvider
{
    public string ProviderName => "AeroTrack";

    private readonly ILogger<AeroTrackProvider> _logger;

    public AeroTrackProvider(ILogger<AeroTrackProvider> logger) => _logger = logger;

    public Task<ProviderFlightStatus?> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken = default)
    {
        var key = flightNumber.Trim().ToUpperInvariant();
        _logger.LogInformation("AeroTrack: looking up {FlightNumber} on {Date}", key, date);

        var raw = BuildStubResponse(key, date);
        if (raw is null)
        {
            _logger.LogInformation("AeroTrack: no data for {FlightNumber}", key);
            return Task.FromResult<ProviderFlightStatus?>(null);
        }

        var status = MapStatus(raw);
        var normalised = new ProviderFlightStatus
        {
            Provider = ProviderName,
            FlightNumber = key,
            Date = date,
            Status = status,
            ScheduledDepartureUtc = raw.Scheduled_Departure_Utc,
            ScheduledArrivalUtc = raw.Scheduled_Arrival_Utc,
            ActualDepartureUtc = raw.Actual_Departure_Utc,
            ActualArrivalUtc = raw.Actual_Arrival_Utc,
            Terminal = raw.Departure_Terminal,
            Gate = raw.Departure_Gate,
            // Delay reason is only meaningful when the flight is actually delayed.
            DelayReason = status == UnifiedFlightStatus.Delayed ? raw.Delay_Reason_Text : null,
            LastUpdatedUtc = raw.Record_Timestamp_Utc
        };

        return Task.FromResult<ProviderFlightStatus?>(normalised);
    }

    /// <summary>Maps AeroTrack's <c>Operational_State</c> (+ time data) to the unified status.</summary>
    private static UnifiedFlightStatus MapStatus(AeroTrackResponse raw)
    {
        var state = raw.Operational_State?.Trim().ToUpperInvariant();

        return state switch
        {
            "CANCELLED" => UnifiedFlightStatus.Cancelled,
            "DIVERTED" => UnifiedFlightStatus.Diverted,
            // Active states are classified by the shared 15-minute rule using actual vs scheduled times.
            "ON_SCHEDULE" or "ON_TIME" or "DELAYED" or "DELAYED_DEPARTURE" or "DELAYED_ARRIVAL"
                => StatusNormalizer.ClassifyByDelay(
                    raw.Scheduled_Departure_Utc, raw.Actual_Departure_Utc,
                    raw.Scheduled_Arrival_Utc, raw.Actual_Arrival_Utc),
            _ => UnifiedFlightStatus.Unknown
        };
    }

    /// <summary>
    /// Hardcoded, deterministic fixtures. Times are built relative to the requested date so the response
    /// is date-aware while remaining fully deterministic.
    /// </summary>
    private static AeroTrackResponse? BuildStubResponse(string flightNumber, DateOnly date)
    {
        DateTimeOffset At(int hour, int minute) => new(date.Year, date.Month, date.Day, hour, minute, 0, TimeSpan.Zero);

        switch (flightNumber)
        {
            case "SK100": // On schedule: +5 min, within threshold
                return new AeroTrackResponse
                {
                    Carrier_Flight_No = flightNumber,
                    Operational_State = "ON_SCHEDULE",
                    Departure_Terminal = "B",
                    Departure_Gate = "B12",
                    Scheduled_Departure_Utc = At(8, 0),
                    Actual_Departure_Utc = At(8, 5),
                    Scheduled_Arrival_Utc = At(10, 0),
                    Actual_Arrival_Utc = At(10, 3),
                    Record_Timestamp_Utc = At(9, 0)
                };

            case "SK200": // Delayed: +45 min, with a delay reason
                return new AeroTrackResponse
                {
                    Carrier_Flight_No = flightNumber,
                    Operational_State = "DELAYED",
                    Departure_Terminal = "A",
                    Departure_Gate = "A7",
                    Scheduled_Departure_Utc = At(8, 0),
                    Actual_Departure_Utc = At(8, 45),
                    Scheduled_Arrival_Utc = At(10, 0),
                    Actual_Arrival_Utc = At(10, 50),
                    Delay_Reason_Text = "Late inbound aircraft",
                    Record_Timestamp_Utc = At(9, 30)
                };

            case "SK300": // Cancelled
                return new AeroTrackResponse
                {
                    Carrier_Flight_No = flightNumber,
                    Operational_State = "CANCELLED",
                    Departure_Terminal = "C",
                    Departure_Gate = "C3",
                    Scheduled_Departure_Utc = At(8, 0),
                    Scheduled_Arrival_Utc = At(10, 0),
                    Record_Timestamp_Utc = At(7, 45)
                };

            case "SK400": // Diverted
                return new AeroTrackResponse
                {
                    Carrier_Flight_No = flightNumber,
                    Operational_State = "DIVERTED",
                    Departure_Terminal = "D",
                    Departure_Gate = "D9",
                    Scheduled_Departure_Utc = At(8, 0),
                    Actual_Departure_Utc = At(8, 2),
                    Scheduled_Arrival_Utc = At(10, 0),
                    Record_Timestamp_Utc = At(10, 30)
                };

            case "SK500": // AeroTrack-only response (QuickFlight returns null)
                return new AeroTrackResponse
                {
                    Carrier_Flight_No = flightNumber,
                    Operational_State = "ON_SCHEDULE",
                    Departure_Terminal = "B",
                    Departure_Gate = "B20",
                    Scheduled_Departure_Utc = At(12, 0),
                    Actual_Departure_Utc = At(12, 4),
                    Scheduled_Arrival_Utc = At(14, 0),
                    Actual_Arrival_Utc = At(14, 6),
                    Record_Timestamp_Utc = At(11, 30)
                };

            case "SK999": // Simulated provider failure
                throw new InvalidOperationException("AeroTrack upstream timeout (simulated).");

            default:
                return null; // SK600, SK700 and any unknown flight: AeroTrack has nothing
        }
    }
}
