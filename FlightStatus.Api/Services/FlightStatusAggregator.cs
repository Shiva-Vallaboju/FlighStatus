using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;

namespace FlightStatus.Api.Services;

/// <summary>
/// Default aggregator. Calls every <see cref="IFlightStatusProvider"/> injected via DI, swallows and
/// logs individual provider failures (graceful degradation), then selects the result with the most
/// recent <c>LastUpdatedUtc</c>. Returns <see cref="UnifiedFlightStatus.Unknown"/> when nobody responds
/// (spec.md section 6).
/// </summary>
public sealed class FlightStatusAggregator : IFlightStatusAggregator
{
    private readonly IEnumerable<IFlightStatusProvider> _providers;
    private readonly ILogger<FlightStatusAggregator> _logger;

    public FlightStatusAggregator(
        IEnumerable<IFlightStatusProvider> providers,
        ILogger<FlightStatusAggregator> logger)
    {
        _providers = providers;
        _logger = logger;
    }

    public async Task<FlightStatusResult> GetFlightStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken = default)
    {
        var normalisedFlightNumber = flightNumber.Trim().ToUpperInvariant();
        var responses = new List<ProviderFlightStatus>();

        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.GetStatusAsync(normalisedFlightNumber, date, cancellationToken);
                if (result is not null)
                {
                    responses.Add(result);
                }
            }
            catch (Exception ex)
            {
                // One provider failing must never fail the whole request.
                _logger.LogWarning(ex,
                    "Provider {Provider} failed for {FlightNumber} on {Date}; continuing with others.",
                    provider.ProviderName, normalisedFlightNumber, date);
            }
        }

        if (responses.Count == 0)
        {
            _logger.LogInformation(
                "No provider returned data for {FlightNumber} on {Date}; returning Unknown.",
                normalisedFlightNumber, date);
            return FlightStatusResult.Unknown(normalisedFlightNumber, date);
        }

        // Prefer the most recently updated record when more than one provider responds.
        var winner = responses
            .OrderByDescending(r => r.LastUpdatedUtc)
            .First();

        _logger.LogInformation(
            "Selected {Provider} (updated {Updated:o}) for {FlightNumber} on {Date}; status {Status}.",
            winner.Provider, winner.LastUpdatedUtc, normalisedFlightNumber, date, winner.Status);

        return FlightStatusResult.FromProvider(normalisedFlightNumber, date, winner);
    }
}
