using FlightStatus.Api.Models;

namespace FlightStatus.Api.Services;

/// <summary>
/// Queries all registered providers, applies the selection rule, and returns a single unified result.
/// </summary>
public interface IFlightStatusAggregator
{
    Task<FlightStatusResult> GetFlightStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken = default);
}
