using AirportsAi.Api.AiCheck;
using AirportsAi.Api.RateLimiting;
using AirportsAi.Application;
using AirportsAi.Infrastructure;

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
    .AddGeminiRateLimiting();

var app = builder.Build();

app.Services.InitialiseReferenceData();

app.UseRateLimiter();

app.MapGet("/", () => "Airports AI server: under construction. The airport tools and chat endpoint are coming soon.");

// The front end calls this on page load to wake the server from sleep.
app.MapGet("/health", () => Results.Ok("ok"));

app.MapAiCheck();

app.Run();
