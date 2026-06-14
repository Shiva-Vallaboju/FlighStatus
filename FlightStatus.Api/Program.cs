using System.Globalization;
using System.Text.Json.Serialization;
using FlightStatus.Api.Providers;
using FlightStatus.Api.Providers.AeroTrack;
using FlightStatus.Api.Providers.QuickFlight;
using FlightStatus.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Serialize enums as their string names (e.g. "OnTime") and use camelCase property names.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

const string FrontendCorsPolicy = "frontend";
builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
    policy.WithOrigins("http://localhost:4200")
          .AllowAnyHeader()
          .AllowAnyMethod()));

// --- Dependency injection ---------------------------------------------------
// Both providers are registered against the IFlightStatusProvider abstraction. The endpoint and the
// aggregator never reference a concrete provider type. Adding a third provider is a one-line change here.
builder.Services.AddScoped<IFlightStatusProvider, AeroTrackProvider>();
builder.Services.AddScoped<IFlightStatusProvider, QuickFlightProvider>();
builder.Services.AddScoped<IFlightStatusAggregator, FlightStatusAggregator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(FrontendCorsPolicy);

// --- Endpoints --------------------------------------------------------------
app.MapGet("/", () => Results.Ok(new { service = "FlightStatus.Api", status = "healthy" }))
   .ExcludeFromDescription();

app.MapGet("/flights/status", async (
    string? flightNumber,
    string? date,
    IFlightStatusAggregator aggregator,
    CancellationToken cancellationToken) =>
{
    // Basic input validation: flight number and date are required (spec.md section 7).
    if (string.IsNullOrWhiteSpace(flightNumber))
    {
        return Results.BadRequest(new { error = "flightNumber is required." });
    }

    if (string.IsNullOrWhiteSpace(date))
    {
        return Results.BadRequest(new { error = "date is required." });
    }

    if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
    {
        return Results.BadRequest(new { error = "date must be in the format yyyy-MM-dd." });
    }

    var result = await aggregator.GetFlightStatusAsync(flightNumber.Trim(), parsedDate, cancellationToken);
    return Results.Ok(result);
})
.WithName("GetFlightStatus")
.WithTags("Flights");

app.Run();

// Exposed so the test project can spin up the app with WebApplicationFactory<Program>.
public partial class Program;
