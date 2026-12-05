using System.Threading.RateLimiting;
using Google.GenAI;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

// Render tells the app which port to listen on through the PORT environment variable.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Every call to Gemini uses free-tier quota, so callers get a few requests a minute between them.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("gemini", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
    });
});

var app = builder.Build();

app.UseRateLimiter();

app.MapGet("/", () => "Airports AI server: under construction. The airport tools and chat endpoint are coming soon.");

// The front end calls this on page load to wake the server from sleep.
app.MapGet("/health", () => Results.Ok("ok"));

// Checks that the key, the model and the route to Google all work. The prompt is fixed, so the
// endpoint cannot be used as a general chatbot.
// The key comes from the GEMINI_API_KEY environment variable on Render, or user secrets locally.
app.MapGet("/ai-check", async (IConfiguration config, CancellationToken cancellationToken) =>
{
    var apiKey = config["GEMINI_API_KEY"];
    if (string.IsNullOrWhiteSpace(apiKey))
    {
        return Results.Problem("GEMINI_API_KEY is not set.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    var model = config["Gemini:Model"]!;
    IChatClient chat = new Client(apiKey: apiKey).AsIChatClient(model);

    try
    {
        var response = await chat.GetResponseAsync("Reply with exactly one word: pong", cancellationToken: cancellationToken);
        return Results.Ok(new { model, reply = response.Text });
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        return Results.Problem($"{ex.GetType().Name}: {ex.Message}", title: $"Gemini call failed (model {model})", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireRateLimiting("gemini");

app.Run();
