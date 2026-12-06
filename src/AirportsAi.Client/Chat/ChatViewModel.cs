using System.Collections.ObjectModel;
using System.Net;
using AirportsAi.Client.Session;
using AirportsAi.Contracts.Ask;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AirportsAi.Client.Chat;

/// <summary>
/// The chat: questions and answers, each answer showing what is happening while it comes. Shared
/// by every app head; a page binds to it and draws it. Updates happen on the thread the command was
/// started on, which is the UI thread when a page starts it.
/// </summary>
public sealed partial class ChatViewModel : ObservableObject
{
    private readonly IAirportsApi _api;
    private readonly IUserSession _session;

    public ChatViewModel(IAirportsApi api, IUserSession session)
    {
        _api = api;
        _session = session;
        Question = "";
    }

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = [];

    /// <summary>
    /// The question being typed.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AskCommand))]
    public partial string Question { get; set; }

    private bool CanAsk() =>
        !string.IsNullOrWhiteSpace(Question) && Question.Trim().Length <= AskRequest.MaxQuestionLength;

    /// <summary>
    /// Asks the typed question. One question at a time; <c>AskCancelCommand</c> stops it.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAsk), IncludeCancelCommand = true)]
    private async Task AskAsync(CancellationToken cancellationToken)
    {
        var question = Question.Trim();
        Question = "";
        Messages.Add(new ChatMessageViewModel(ChatRole.User, question, ChatMessageState.Done));

        var reply = new ChatMessageViewModel(ChatRole.Assistant, "", ChatMessageState.Answering) { Status = "Asking the AI…" };
        Messages.Add(reply);

        try
        {
            await AnswerAsync(new AskRequest(question), reply, signInAgainIfRefused: true, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            reply.Stop();
        }
        catch (OperationCanceledException)
        {
            reply.Fail("The answer took too long to come. Please try again.");
        }
        catch (AirportsApiException ex)
        {
            reply.Fail(Explain(ex));
        }
        catch (HttpRequestException)
        {
            reply.Fail("Can't reach the Airports AI service. Check your connection and try again.");
        }
    }

    // A refused token (expired, say) is renewed once, and the question asked again.
    private async Task AnswerAsync(AskRequest request, ChatMessageViewModel reply, bool signInAgainIfRefused, CancellationToken cancellationToken)
    {
        var token = await _session.GetAccessTokenAsync(cancellationToken);
        try
        {
            await foreach (var askEvent in _api.AskAsync(request, token, cancellationToken))
            {
                Apply(askEvent, reply);
            }
        }
        catch (AirportsApiException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized && signInAgainIfRefused)
        {
            await _session.ForgetTokenAsync(cancellationToken);
            await AnswerAsync(request, reply, signInAgainIfRefused: false, cancellationToken);
        }
    }

    private static void Apply(AskEvent askEvent, ChatMessageViewModel reply)
    {
        switch (askEvent)
        {
            case AskEvent.AskingModel { Details: var asking }:
                reply.Status = asking.Attempt == 1
                    ? "Asking the AI…"
                    : $"Asking the AI again (try {asking.Attempt} of {asking.Attempts})…";
                break;

            case AskEvent.RetryingModel { Details: var retrying }:
                reply.Status = $"The AI is busy. Trying again in {Math.Ceiling(retrying.PauseSeconds):0} s…";
                break;

            case AskEvent.CallingTool { Details: var calling }:
                reply.Status = Describe(calling.Tool);
                break;

            case AskEvent.ToolResult { Call: var call }:
                reply.ToolCalls.Add(call);
                break;

            case AskEvent.Answered { Response: var response }:
                reply.Answer(response);
                break;

            case AskEvent.Failed { Problem: var problem }:
                reply.Fail(problem.Detail ?? problem.Title ?? "The AI could not answer.");
                break;
        }
    }

    // What the AI is doing, in words, for each of the MCP server's tools.
    private static string Describe(string tool) => tool switch
    {
        "find_territories" => "Looking up countries…",
        "search_airports" => "Searching airports…",
        "airports_near" => "Finding airports nearby…",
        "extreme_airports" => "Finding the furthest airports…",
        "get_airport" => "Looking up an airport…",
        "list_continents" => "Listing continents…",
        _ => $"Using {tool}…",
    };

    private static string Explain(AirportsApiException refusal) => refusal.StatusCode switch
    {
        HttpStatusCode.TooManyRequests => "That's a lot of questions. Please wait a little, then try again.",
        HttpStatusCode.Unauthorized => "Couldn't sign in to the Airports AI service. Please try again.",
        HttpStatusCode.BadRequest when refusal.Problem?.Errors is { Count: > 0 } errors =>
            string.Join(" ", errors.Values.SelectMany(messages => messages)),
        _ => refusal.Message,
    };
}
