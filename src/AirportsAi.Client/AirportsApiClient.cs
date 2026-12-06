using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirportsAi.Contracts.Ask;
using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client;

/// <summary>
/// The Airports AI API as the app uses it: signing in as a demo user, and asking a question while
/// watching it being answered. A refusal arrives as an <see cref="AirportsApiException"/>; once the
/// stream has started, a failure arrives as its last event instead.
/// </summary>
public sealed class AirportsApiClient(HttpClient httpClient)
{
    private const string EventStream = "text/event-stream";

    // As the API writes them: camel-case names, enums included.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Signs in as a demo user, for example "alice" or "bob", and returns a token for the API.
    /// </summary>
    public async Task<DemoTokenResponse> SignInAsync(string user, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/demo/token", new DemoTokenRequest(user), Json, cancellationToken);
        await ThrowIfRefusedAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<DemoTokenResponse>(Json, cancellationToken)
            ?? throw new AirportsApiException(response.StatusCode, null);
    }

    /// <summary>
    /// Asks a question and yields each step of the answer as it happens, ending with
    /// <see cref="AskEvent.Answered"/> or <see cref="AskEvent.Failed"/>.
    /// </summary>
    public async IAsyncEnumerable<AskEvent> AskAsync(
        AskRequest question,
        string accessToken,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/ask/stream")
        {
            Content = JsonContent.Create(question, options: Json),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.ParseAdd(EventStream);

        // Headers only, so the events can be read as they arrive rather than once all have.
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await ThrowIfRefusedAsync(response, cancellationToken);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            if (ToEvent(item) is { } askEvent)
            {
                yield return askEvent;
            }
        }
    }

    // Event types this client does not know, perhaps added to the API since, are skipped.
    private static AskEvent? ToEvent(SseItem<string> item) => item.EventType switch
    {
        AskEventTypes.AskingModel => new AskEvent.AskingModel(Read<AskingModelEvent>(item)),
        AskEventTypes.RetryingModel => new AskEvent.RetryingModel(Read<RetryingModelEvent>(item)),
        AskEventTypes.CallingTool => new AskEvent.CallingTool(Read<CallingToolEvent>(item)),
        AskEventTypes.ToolResult => new AskEvent.ToolResult(Read<AskToolCall>(item)),
        AskEventTypes.Answer => new AskEvent.Answered(Read<AskResponse>(item)),
        AskEventTypes.Failed => new AskEvent.Failed(Read<ApiProblem>(item)),
        _ => null,
    };

    private static T Read<T>(SseItem<string> item) =>
        JsonSerializer.Deserialize<T>(item.Data, Json)
        ?? throw new JsonException($"The API sent an empty '{item.EventType}' event.");

    private static async Task ThrowIfRefusedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw new AirportsApiException(response.StatusCode, await ReadProblemAsync(response, cancellationToken));
    }

    // Problem details when the API sent them; a 401 or 429, for example, may come with no body.
    private static async Task<ApiProblem?> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return response.Content.Headers.ContentLength is 0
                ? null
                : await response.Content.ReadFromJsonAsync<ApiProblem>(Json, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
