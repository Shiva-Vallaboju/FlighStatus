namespace FlightStatus.Api.Models;

/// <summary>
/// The unified result returned to the client by <c>GET /flights/status</c>.
/// Provider-specific fields (terminal, gate, delay reason, actual times) are nullable and are simply
/// omitted by the UI when not present.
/// </summary>
public sealed record FlightStatusResult
{
    public required string FlightNumber { get; init; }
    public required DateOnly Date { get; init; }
    public required UnifiedFlightStatus Status { get; init; }

    /// <summary>The winning provider's name, or <c>null</c> when no provider responded.</summary>
    public string? Source { get; init; }

    /// <summary>Human-readable summary, primarily useful for the <see cref="UnifiedFlightStatus.Unknown"/> case.</summary>
    public required string Message { get; init; }

    public DateTimeOffset? ScheduledDepartureUtc { get; init; }
    public DateTimeOffset? ScheduledArrivalUtc { get; init; }
    public DateTimeOffset? ActualDepartureUtc { get; init; }
    public DateTimeOffset? ActualArrivalUtc { get; init; }
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }
    public DateTimeOffset? LastUpdatedUtc { get; init; }

    /// <summary>Builds a result from the winning provider's normalised record.</summary>
    public static FlightStatusResult FromProvider(string flightNumber, DateOnly date, ProviderFlightStatus p) => new()
    {
        FlightNumber = flightNumber,
        Date = date,
        Status = p.Status,
        Source = p.Provider,
        Message = $"Flight {flightNumber} on {date:yyyy-MM-dd} is {p.Status} (source: {p.Provider}).",
        ScheduledDepartureUtc = p.ScheduledDepartureUtc,
        ScheduledArrivalUtc = p.ScheduledArrivalUtc,
        ActualDepartureUtc = p.ActualDepartureUtc,
        ActualArrivalUtc = p.ActualArrivalUtc,
        Terminal = p.Terminal,
        Gate = p.Gate,
        DelayReason = p.DelayReason,
        LastUpdatedUtc = p.LastUpdatedUtc
    };

    /// <summary>Builds the result used when no provider returned usable data.</summary>
    public static FlightStatusResult Unknown(string flightNumber, DateOnly date) => new()
    {
        FlightNumber = flightNumber,
        Date = date,
        Status = UnifiedFlightStatus.Unknown,
        Source = null,
        Message = $"No flight data provider returned a result for {flightNumber} on {date:yyyy-MM-dd}."
    };
}
