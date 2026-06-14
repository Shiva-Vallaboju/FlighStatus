using FlightStatus.Api.Models;

namespace FlightStatus.Api.Normalization;

/// <summary>
/// Central place for the normalisation rules shared by providers. Keeping the 15-minute threshold and
/// the delay classification in one spot makes the rule unit-testable and impossible to duplicate
/// inconsistently across providers (spec.md sections 2 and 5).
/// </summary>
public static class StatusNormalizer
{
    /// <summary>A flight within this many minutes of schedule is considered on time (inclusive).</summary>
    public const int OnTimeThresholdMinutes = 15;

    /// <summary>
    /// Classifies an <b>active</b> flight (not cancelled/diverted) as <see cref="UnifiedFlightStatus.OnTime"/>
    /// or <see cref="UnifiedFlightStatus.Delayed"/> using the worst of the departure and arrival delays.
    /// Returns <see cref="UnifiedFlightStatus.Unknown"/> when no delay can be computed.
    /// </summary>
    public static UnifiedFlightStatus ClassifyByDelay(
        DateTimeOffset? scheduledDeparture, DateTimeOffset? actualDeparture,
        DateTimeOffset? scheduledArrival, DateTimeOffset? actualArrival)
    {
        var delays = new List<double>();

        if (scheduledDeparture.HasValue && actualDeparture.HasValue)
            delays.Add((actualDeparture.Value - scheduledDeparture.Value).TotalMinutes);

        if (scheduledArrival.HasValue && actualArrival.HasValue)
            delays.Add((actualArrival.Value - scheduledArrival.Value).TotalMinutes);

        if (delays.Count == 0)
            return UnifiedFlightStatus.Unknown;

        // Beyond the threshold on either leg => Delayed. Early or on-time => OnTime.
        return delays.Max() > OnTimeThresholdMinutes
            ? UnifiedFlightStatus.Delayed
            : UnifiedFlightStatus.OnTime;
    }
}
