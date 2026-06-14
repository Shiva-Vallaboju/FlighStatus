using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Abstraction over a flight-data provider. Concrete implementations own the knowledge of their raw
/// response shape and vocabulary, and return a normalised <see cref="ProviderFlightStatus"/>.
/// The endpoint and aggregator depend only on this interface (spec.md section 4).
/// </summary>
public interface IFlightStatusProvider
{
    /// <summary>Stable, human-readable provider name, used as the result's <c>source</c>.</summary>
    string ProviderName { get; }

    /// <summary>
    /// Returns the normalised status for the flight/date, or <c>null</c> when this provider has no
    /// usable data. Implementations return <c>null</c> for "no data"; transport-style failures may
    /// throw and are handled gracefully by the aggregator.
    /// </summary>
    Task<ProviderFlightStatus?> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken = default);
}
