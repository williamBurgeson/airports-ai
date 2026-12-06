using AirportsAi.Api.AiCheck;
using AirportsAi.Api.RateLimiting;
using AirportsAi.Application;
using AirportsAi.Infrastructure;
using AirportsAi.Presentation;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Render tells the app which port to listen on through the PORT environment variable.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

    // The MCP tools call the REST API on the app's own port, unless told otherwise.
    builder.Configuration["Mcp:ApiBaseUrl"] ??= $"http://localhost:{port}/";
}

// Render ends HTTPS at its proxy and forwards plain HTTP, saying in X-Forwarded-Proto and
// X-Forwarded-For how the request really arrived and from whom. Its proxy addresses are not fixed,
// so the headers are trusted from any address.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddPresentation(builder.Configuration)
    .AddGeminiRateLimiting();

var app = builder.Build();

app.UseForwardedHeaders();

app.Services.InitialiseReferenceData();

// Before authentication, so a browser's preflight check is answered without a token.
app.UseCors();

app.UseAuthentication();

// After the forwarded headers, so limits are counted per real client address, not per proxy.
app.UseRateLimiter();
app.UseAuthorization();
app.UsePresentationSwaggerUi();

// Kept out of the OpenAPI document, which describes the API itself.
app.MapGet("/", () => "Airports AI server. The REST API is described at /swagger and /scalar; questions in plain English go to POST /api/ask.")
    .ExcludeFromDescription();

// The front end calls this on page load to wake the server from sleep.
app.MapGet("/health", () => Results.Ok("ok"))
    .ExcludeFromDescription();

app.MapAiCheck();
app.MapPresentation();

app.Run();

// Lets the API tests start the app with WebApplicationFactory<Program>.
public partial class Program;
