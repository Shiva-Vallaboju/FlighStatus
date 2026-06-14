using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>
/// End-to-end tests for the HTTP contract: input validation (400s) and a successful 200 lookup
/// (spec.md section 7 and 10).
/// </summary>
public class FlightStatusEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FlightStatusEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Missing_flightNumber_returns_400()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/flights/status?date=2026-06-14");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Missing_date_returns_400()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/flights/status?flightNumber=SK100");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Bad_date_format_returns_400()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/flights/status?flightNumber=SK100&date=14-06-2026");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Valid_request_returns_200_with_status()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/flights/status?flightNumber=SK200&date=2026-06-14");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Delayed", json.GetProperty("status").GetString());
        Assert.Equal("SK200", json.GetProperty("flightNumber").GetString());
    }

    [Fact]
    public async Task Unknown_flight_returns_200_with_Unknown_status()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/flights/status?flightNumber=ZZ999&date=2026-06-14");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Unknown", json.GetProperty("status").GetString());
        Assert.True(json.GetProperty("source").ValueKind == JsonValueKind.Null);
    }
}
