using System.Net;
using System.Runtime.CompilerServices;
using AirportsAi.Contracts.Ask;
using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client.Tests.Fakes;

/// <summary>
/// Stands in for the API behind <see cref="IAirportsApi"/>: signs anyone in, counting how often,
/// and answers each question by playing its script.
/// </summary>
public sealed class ScriptedApi(TimeProvider? timeProvider = null) : IAirportsApi
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    /// <summary>
    /// Plays each question's answer, given the question and the token sent with it.
    /// </summary>
    public Func<AskRequest, string, CancellationToken, IAsyncEnumerable<AskEvent>> Script { get; set; } =
        (_, _, _) => Events();

    public int SignIns { get; private set; }

    public List<(AskRequest Question, string Token)> Questions { get; } = [];

    public Task<DemoTokenResponse> SignInAsync(string user, CancellationToken cancellationToken = default)
    {
        SignIns++;
        return Task.FromResult(new DemoTokenResponse(
            $"token-{SignIns}", "Bearer", _time.GetUtcNow().AddHours(1), user, "booker", "airports-ai-api"));
    }

    public IAsyncEnumerable<AskEvent> AskAsync(AskRequest question, string accessToken, CancellationToken cancellationToken = default)
    {
        Questions.Add((question, accessToken));
        return Script(question, accessToken, cancellationToken);
    }

    public static async IAsyncEnumerable<AskEvent> Events(params AskEvent[] events)
    {
        foreach (var askEvent in events)
        {
            await Task.Yield();
            yield return askEvent;
        }
    }

    // Refused before any event, as the API refuses before its stream starts.
    public static async IAsyncEnumerable<AskEvent> Refused(HttpStatusCode status)
    {
        await Task.FromException(new AirportsApiException(status, null));
        yield break;
    }

    public static async IAsyncEnumerable<AskEvent> ThenWaitForever(
        AskEvent first, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return first;
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}
