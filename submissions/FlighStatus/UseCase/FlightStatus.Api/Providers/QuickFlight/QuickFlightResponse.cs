namespace FlightStatus.Api.Providers.QuickFlight;

/// <summary>
/// Raw QuickFlight payload. QuickFlight is minimal: a status word and scheduled times only — no gate,
/// terminal, actual times or delay reason. Its terse field naming is mirrored here on purpose.
/// </summary>
internal sealed record QuickFlightResponse
{
    public required string flight { get; init; }

    /// <summary>e.g. OK, LATE, CXL, DIV.</summary>
    public required string state { get; init; }

    public DateTimeOffset? sched_dep { get; init; }
    public DateTimeOffset? sched_arr { get; init; }

    public required DateTimeOffset updated { get; init; }
}
