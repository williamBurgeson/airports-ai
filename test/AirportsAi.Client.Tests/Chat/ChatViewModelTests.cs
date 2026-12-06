using System.ComponentModel;
using System.Net;
using System.Text.Json;
using AirportsAi.Client.Chat;
using AirportsAi.Client.Markdown;
using AirportsAi.Client.Session;
using AirportsAi.Client.Tests.Fakes;
using AirportsAi.Contracts.Ask;
using AwesomeAssertions;

namespace AirportsAi.Client.Tests.Chat;

/// <summary>
/// The chat as a page sees it, against a scripted API.
/// </summary>
public class ChatViewModelTests
{
    private static readonly JsonElement Arguments = JsonSerializer.SerializeToElement(new { direction = "north" });
    private static readonly AskToolCall NorthernmostCall =
        new("extreme_airports", Arguments, false, JsonSerializer.SerializeToElement(new { items = new[] { new { code = "YLT" } } }));

    private readonly ScriptedApi _api = new();
    private readonly ChatViewModel _chat;

    public ChatViewModelTests() => _chat = new ChatViewModel(_api, new DemoUserSession(_api, new InMemoryTokenStore(), TimeProvider.System));

    [Fact]
    public async Task A_Question_And_Its_Answer_Join_The_Chat()
    {
        _api.Script = (_, _, _) => ScriptedApi.Events(
            new AskEvent.Answered(new AskResponse("Alert, in Canada.", [NorthernmostCall])));

        await AskAsync("  Most northerly airport?  ");

        _chat.Messages.Should().SatisfyRespectively(
            question =>
            {
                question.Role.Should().Be(ChatRole.User);
                question.Text.Should().Be("Most northerly airport?");
            },
            answer =>
            {
                answer.Role.Should().Be(ChatRole.Assistant);
                answer.Text.Should().Be("Alert, in Canada.");
                answer.State.Should().Be(ChatMessageState.Done);
                answer.Status.Should().BeNull();
                answer.ToolCalls.Should().Equal(NorthernmostCall);
            });
        _chat.Question.Should().BeEmpty("the box is cleared for the next question");
        _api.Questions.Should().ContainSingle().Which.Question.Question.Should().Be("Most northerly airport?");
    }

    [Fact]
    public async Task An_Answer_Is_Read_From_Its_Markdown_And_A_Question_Kept_As_Typed()
    {
        _api.Script = (_, _, _) => ScriptedApi.Events(
            new AskEvent.Answered(new AskResponse("The nearest is **London City**.", [])));

        await AskAsync("Is **this** bold?");

        _chat.Messages[0].Content.Should().BeEquivalentTo(MarkdownContent.Plain("Is **this** bold?"));
        _chat.Messages[1].Content.Should().BeEquivalentTo(MarkdownReader.Read("The nearest is **London City**."));
        _chat.Messages[1].Content.Blocks.Should().ContainSingle().Which.Should().BeOfType<ContentBlock.Paragraph>()
            .Which.Runs.Should().Contain(new TextRun("London City", TextStyle.Bold));
    }

    [Fact]
    public async Task The_Status_Says_What_Is_Happening_As_The_Answer_Comes()
    {
        _api.Script = (_, _, _) => ScriptedApi.Events(
            new AskEvent.AskingModel(new AskingModelEvent(1, 5)),
            new AskEvent.RetryingModel(new RetryingModelEvent(1, 5, 1.3, "busy")),
            new AskEvent.AskingModel(new AskingModelEvent(2, 5)),
            new AskEvent.CallingTool(new CallingToolEvent("search_airports", Arguments)),
            new AskEvent.Answered(new AskResponse("Done.", [])));
        List<string?> statuses = [];
        _chat.Messages.CollectionChanged += (_, change) =>
        {
            foreach (ChatMessageViewModel message in change.NewItems ?? Array.Empty<ChatMessageViewModel>())
            {
                if (message.Role == ChatRole.Assistant)
                {
                    statuses.Add(message.Status);
                    message.PropertyChanged += (_, property) => RecordStatus(message, property, statuses);
                }
            }
        };

        await AskAsync("Airports in Finland?");

        statuses.Should().Equal(
            "Asking the AI…",
            "The AI is busy. Trying again in 2 s…",
            "Asking the AI again (try 2 of 5)…",
            "Searching airports…",
            null);
    }

    [Fact]
    public async Task Tool_Results_Show_As_They_Arrive_Before_The_Answer()
    {
        _api.Script = (_, _, cancellationToken) =>
            ScriptedApi.ThenWaitForever(new AskEvent.ToolResult(NorthernmostCall), cancellationToken);

        var asking = StartAsking("Most northerly airport?");
        await WaitUntil(() => _chat.Messages.Count == 2 && _chat.Messages[1].ToolCalls.Count == 1);
        var answer = _chat.Messages[1];
        _chat.AskCancelCommand.Execute(null);
        await asking;

        answer.ToolCalls.Should().Equal(NorthernmostCall);
    }

    [Fact]
    public async Task The_Airports_Found_Show_As_Cards_And_The_Answer_Is_No_Longer_Answering()
    {
        var londonCity = new AskToolCall(
            "search_airports",
            Arguments,
            false,
            JsonSerializer.SerializeToElement(new { items = new[] { new { code = "LCY", name = "London City", city = "London", latitude = 51.505 } } }));
        _api.Script = (_, _, _) => ScriptedApi.Events(new AskEvent.Answered(new AskResponse("London City.", [londonCity])));

        await AskAsync("Airports in London?");

        var answer = _chat.Messages[1];
        answer.Airports.Should().ContainSingle().Which.Code.Should().Be("LCY");
        answer.IsAnswering.Should().BeFalse();
    }

    [Fact]
    public async Task A_Failed_Answer_Says_Why()
    {
        _api.Script = (_, _, _) => ScriptedApi.Events(
            new AskEvent.Failed(new ApiProblem("The AI is unavailable", 503, "Today's allowance of free AI calls has been used up.")));

        await AskAsync("Anything?");

        var answer = _chat.Messages[1];
        answer.State.Should().Be(ChatMessageState.Failed);
        answer.Text.Should().Be("Today's allowance of free AI calls has been used up.");
    }

    [Fact]
    public async Task A_Refused_Token_Is_Renewed_Once_And_The_Question_Asked_Again()
    {
        _api.Script = (_, token, _) => token == "token-1"
            ? ScriptedApi.Refused(HttpStatusCode.Unauthorized)
            : ScriptedApi.Events(new AskEvent.Answered(new AskResponse("Answered after signing in again.", [])));

        await AskAsync("Anything?");

        _chat.Messages[1].Text.Should().Be("Answered after signing in again.");
        _api.Questions.Select(q => q.Token).Should().Equal("token-1", "token-2");
    }

    [Fact]
    public async Task A_Token_Refused_Twice_Is_Not_Tried_A_Third_Time()
    {
        _api.Script = (_, _, _) => ScriptedApi.Refused(HttpStatusCode.Unauthorized);

        await AskAsync("Anything?");

        _chat.Messages[1].State.Should().Be(ChatMessageState.Failed);
        _api.Questions.Should().HaveCount(2);
    }

    [Fact]
    public async Task Asking_Too_Often_Says_To_Wait()
    {
        _api.Script = (_, _, _) => ScriptedApi.Refused(HttpStatusCode.TooManyRequests);

        await AskAsync("Anything?");

        _chat.Messages[1].Text.Should().Contain("wait a little");
    }

    [Fact]
    public async Task An_Unreachable_Service_Says_To_Check_The_Connection()
    {
        _api.Script = (_, _, _) => throw new HttpRequestException("No such host is known.");

        await AskAsync("Anything?");

        _chat.Messages[1].Text.Should().Contain("Can't reach");
    }

    [Fact]
    public async Task Stopping_Ends_The_Answer_As_Stopped()
    {
        _api.Script = (_, _, cancellationToken) =>
            ScriptedApi.ThenWaitForever(new AskEvent.AskingModel(new AskingModelEvent(1, 5)), cancellationToken);

        var asking = StartAsking("Anything?");
        await WaitUntil(() => _chat.Messages.Count == 2);
        _chat.AskCancelCommand.Execute(null);
        await asking;

        _chat.Messages[1].State.Should().Be(ChatMessageState.Stopped);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_Empty_Question_Cannot_Be_Asked(string question)
    {
        _chat.Question = question;

        _chat.AskCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void A_Question_Over_The_Length_Limit_Cannot_Be_Asked()
    {
        _chat.Question = new string('a', AskRequest.MaxQuestionLength + 1);

        _chat.AskCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task Only_One_Question_Is_Asked_At_A_Time()
    {
        _api.Script = (_, _, cancellationToken) =>
            ScriptedApi.ThenWaitForever(new AskEvent.AskingModel(new AskingModelEvent(1, 5)), cancellationToken);
        var asking = StartAsking("First question?");
        _chat.Question = "Another question?";

        var canAskAgain = _chat.AskCommand.CanExecute(null);
        _chat.AskCancelCommand.Execute(null);
        await asking;

        canAskAgain.Should().BeFalse();
    }

    private Task AskAsync(string question) => StartAsking(question);

    // Types the question and presses ask, as a page would; the task ends when the answer does.
    private Task StartAsking(string question)
    {
        _chat.Question = question;
        return _chat.AskCommand.ExecuteAsync(null);
    }

    private static void RecordStatus(ChatMessageViewModel message, PropertyChangedEventArgs property, List<string?> statuses)
    {
        if (property.PropertyName == nameof(ChatMessageViewModel.Status))
        {
            statuses.Add(message.Status);
        }
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}
