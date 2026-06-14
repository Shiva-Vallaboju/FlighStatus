namespace FlightStatus.Api.Models;

/// <summary>
/// The single, provider-agnostic status vocabulary that every provider response is normalised into.
/// See spec.md section 3 for the meaning of each value.
/// </summary>
public enum UnifiedFlightStatus
{
    /// <summary>Departing/arrived within 15 minutes of schedule.</summary>
    OnTime,

    /// <summary>Departure or arrival pushed beyond 15 minutes.</summary>
    Delayed,

    /// <summary>Flight will not operate.</summary>
    Cancelled,

    /// <summary>Flight landed at a different airport.</summary>
    Diverted,

    /// <summary>Provider returned no usable status.</summary>
    Unknown
}
