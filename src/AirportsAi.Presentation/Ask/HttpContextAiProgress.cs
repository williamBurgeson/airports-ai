using AirportsAi.Application.Ai;
using Microsoft.AspNetCore.Http;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// Passes the AI model's progress to the current request's <see cref="AskProgress"/>, if it has one:
/// only a streamed question does. The model client is shared by every request, so it reports here
/// and this finds the request it belongs to.
/// </summary>
public sealed class HttpContextAiProgress(IHttpContextAccessor httpContextAccessor) : IAiProgress
{
    public void AskingModel(int attempt, int attempts) => Current?.AskingModel(attempt, attempts);

    public void RetryingModel(int attempt, int attempts, TimeSpan pause, string reason) =>
        Current?.RetryingModel(attempt, attempts, pause, reason);

    private AskProgress? Current => httpContextAccessor.HttpContext?.Features.Get<AskProgress>();
}
