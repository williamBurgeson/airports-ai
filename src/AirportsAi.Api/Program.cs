using AirportsAi.Api.AiCheck;
using AirportsAi.Api.RateLimiting;
using AirportsAi.Application;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;

var builder = WebApplication.CreateBuilder(args);

// Render tells the app which port to listen on through the PORT environment variable.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddPresentation()
    .AddGeminiRateLimiting();

var app = builder.Build();

app.Services.InitialiseReferenceData();

app.UseRateLimiter();
app.UsePresentationSwaggerUi();

// Kept out of the OpenAPI document, which describes the API itself.
app.MapGet("/", () => "Airports AI server. The REST API is described at /swagger and /scalar; the AI chat endpoint is coming soon.")
    .ExcludeFromDescription();

// The front end calls this on page load to wake the server from sleep.
app.MapGet("/health", () => Results.Ok("ok"))
    .ExcludeFromDescription();

app.MapAiCheck();
app.MapPresentation();

app.Run();

// Lets the API tests start the app with WebApplicationFactory<Program>.
public partial class Program;
