namespace FlightStatus.Api.Providers.AeroTrack;

/// <summary>
/// Raw AeroTrack payload. AeroTrack is verbose and uses its own field naming — this DTO mirrors that
/// naming deliberately so the normalisation step (in <see cref="AeroTrackProvider"/>) is the only place
/// that understands AeroTrack's vocabulary.
/// </summary>
internal sealed record AeroTrackResponse
{
    public required string Carrier_Flight_No { get; init; }

    /// <summary>e.g. ON_SCHEDULE, DELAYED, CANCELLED, DIVERTED.</summary>
    public required string Operational_State { get; init; }

    public string? Departure_Terminal { get; init; }
    public string? Departure_Gate { get; init; }

    public DateTimeOffset? Scheduled_Departure_Utc { get; init; }
    public DateTimeOffset? Actual_Departure_Utc { get; init; }
    public DateTimeOffset? Scheduled_Arrival_Utc { get; init; }
    public DateTimeOffset? Actual_Arrival_Utc { get; init; }

    public string? Delay_Reason_Text { get; init; }

    public required DateTimeOffset Record_Timestamp_Utc { get; init; }
}
