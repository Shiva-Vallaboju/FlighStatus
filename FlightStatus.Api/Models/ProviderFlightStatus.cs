namespace FlightStatus.Api.Models;

/// <summary>
/// A single provider's response after it has normalised its own raw payload into the unified shape.
/// The aggregator only ever works with this type — never with raw provider DTOs.
/// </summary>
public sealed record ProviderFlightStatus
{
    /// <summary>Display name of the provider that produced this result (e.g. "AeroTrack").</summary>
    public required string Provider { get; init; }

    /// <summary>The queried flight number (normalised: upper-case, trimmed).</summary>
    public required string FlightNumber { get; init; }

    /// <summary>The queried date.</summary>
    public required DateOnly Date { get; init; }

    /// <summary>The unified status this provider mapped to.</summary>
    public required UnifiedFlightStatus Status { get; init; }

    public DateTimeOffset? ScheduledDepartureUtc { get; init; }
    public DateTimeOffset? ScheduledArrivalUtc { get; init; }

    /// <summary>Actual departure time — AeroTrack only.</summary>
    public DateTimeOffset? ActualDepartureUtc { get; init; }

    /// <summary>Actual arrival time — AeroTrack only.</summary>
    public DateTimeOffset? ActualArrivalUtc { get; init; }

    /// <summary>Departure terminal — AeroTrack only.</summary>
    public string? Terminal { get; init; }

    /// <summary>Departure gate — AeroTrack only.</summary>
    public string? Gate { get; init; }

    /// <summary>Reason for delay — AeroTrack only, present when delayed.</summary>
    public string? DelayReason { get; init; }

    /// <summary>
    /// When the provider last refreshed this record. Used by the aggregator to choose the most
    /// recent result when more than one provider responds.
    /// </summary>
    public required DateTimeOffset LastUpdatedUtc { get; init; }
}
