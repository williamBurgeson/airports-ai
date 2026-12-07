using System.Net;
using System.Text.Json;
using AirportsAi.Client.Tests.Fakes;
using AirportsAi.Contracts.Ask;
using AwesomeAssertions;

namespace AirportsAi.Client.Tests;

/// <summary>
/// The API client against a fake API: what it sends, and how it reads what comes back.
/// </summary>
public class AirportsApiClientTests
{
    private const string Token = "a-token";

    private readonly FakeApi _api = new();

    [Fact]
    public async Task Signing_In_Posts_The_User_And_Returns_The_Token()
    {
        _api.Respond = _ => FakeApi.Json(HttpStatusCode.OK, """
            { "accessToken": "a-token", "tokenType": "Bearer", "expiresAt": "2026-12-07T10:00:00+00:00",
              "user": "alice", "role": "booker", "audience": "airports-ai-api" }
            """);

        var token = await _api.Client().SignInAsync("alice", TestContext.Current.CancellationToken);

        token.AccessToken.Should().Be("a-token");
        token.Role.Should().Be("booker");
        _api.LastRequest!.RequestUri!.AbsolutePath.Should().Be("/api/demo/token");
        JsonDocument.Parse(_api.LastRequestBody!).RootElement.GetProperty("user").GetString().Should().Be("alice");
    }

    [Fact]
    public async Task A_Refused_Sign_In_Says_Why()
    {
        _api.Respond = _ => FakeApi.Json(HttpStatusCode.BadRequest, """
            { "title": "One or more validation errors occurred.", "status": 400,
              "errors": { "user": [ "'carol' is not a demo user. Users: alice, bob." ] } }
            """);

        var signIn = () => _api.Client().SignInAsync("carol", TestContext.Current.CancellationToken);

        var refusal = (await signIn.Should().ThrowAsync<AirportsApiException>()).Which;
        refusal.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        refusal.Problem!.Errors!["user"].Should().ContainSingle().Which.Should().Contain("not a demo user");
    }

    [Fact]
    public async Task Asking_Sends_The_Question_And_Location_With_The_Token()
    {
        _api.Respond = _ => FakeApi.Stream();

        await AskAsync(new AskRequest("Airports near me?", new AskLocation(51.5, -0.13)));

        var request = _api.LastRequest!;
        request.Method.Should().Be(HttpMethod.Post);
        request.RequestUri!.AbsolutePath.Should().Be("/api/ask/stream");
        request.Headers.Authorization!.ToString().Should().Be($"Bearer {Token}");
        request.Headers.Accept.ToString().Should().Be("text/event-stream");
        request.Options.TryGetValue(AirportsApiClient.BrowserStreaming, out var streaming).Should().BeTrue();
        streaming.Should().BeTrue("in a browser, events must arrive as they happen, not all at the end");
        var body = JsonDocument.Parse(_api.LastRequestBody!).RootElement;
        body.GetProperty("question").GetString().Should().Be("Airports near me?");
        body.GetProperty("location").GetProperty("latitude").GetDouble().Should().Be(51.5);
    }

    [Fact]
    public async Task Each_Event_Arrives_Typed_And_In_Order()
    {
        _api.Respond = _ => FakeApi.Stream(
            ("askingModel", """{"attempt":1,"attempts":5}"""),
            ("retryingModel", """{"attempt":1,"attempts":5,"pauseSeconds":1.3,"reason":"busy"}"""),
            ("askingModel", """{"attempt":2,"attempts":5}"""),
            ("callingTool", """{"tool":"extreme_airports","arguments":{"direction":"north"}}"""),
            ("toolResult", """{"tool":"extreme_airports","arguments":{"direction":"north"},"isError":false,"result":{"items":[{"code":"YLT"}]}}"""),
            ("answer", """{"answer":"Alert, in Canada.","toolCalls":[]}"""));

        var events = await AskAsync(new AskRequest("Most northerly airport?"));

        events.Should().SatisfyRespectively(
            e => e.Should().Be(new AskEvent.AskingModel(new AskingModelEvent(1, 5))),
            e => e.Should().BeOfType<AskEvent.RetryingModel>().Which.Details.PauseSeconds.Should().Be(1.3),
            e => e.Should().Be(new AskEvent.AskingModel(new AskingModelEvent(2, 5))),
            e => e.Should().BeOfType<AskEvent.CallingTool>().Which.Details.Tool.Should().Be("extreme_airports"),
            e => e.Should().BeOfType<AskEvent.ToolResult>().Which.Call.Result
                .GetProperty("items")[0].GetProperty("code").GetString().Should().Be("YLT"),
            e => e.Should().BeOfType<AskEvent.Answered>().Which.Response.Answer.Should().Be("Alert, in Canada."));
    }

    [Fact]
    public async Task A_Stream_That_Ends_In_Failure_Says_Why()
    {
        _api.Respond = _ => FakeApi.Stream(
            ("failed", """{"title":"The AI is unavailable","status":503,"detail":"Today's allowance of free AI calls has been used up."}"""));

        var events = await AskAsync(new AskRequest("Anything?"));

        events.Should().ContainSingle().Which.Should().BeOfType<AskEvent.Failed>()
            .Which.Problem.Should().Be(new ApiProblem("The AI is unavailable", 503, "Today's allowance of free AI calls has been used up."));
    }

    [Fact]
    public async Task Events_Added_To_The_Api_Since_Are_Skipped()
    {
        _api.Respond = _ => FakeApi.Stream(
            ("somethingNew", """{"anything":true}"""),
            ("answer", """{"answer":"Still fine.","toolCalls":[]}"""));

        var events = await AskAsync(new AskRequest("Anything?"));

        events.Should().ContainSingle().Which.Should().BeOfType<AskEvent.Answered>();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task A_Refusal_Before_The_Stream_Starts_Gives_Its_Status_Even_Without_A_Body(HttpStatusCode status)
    {
        _api.Respond = _ => new HttpResponseMessage(status);

        var ask = () => AskAsync(new AskRequest("Anything?"));

        var refusal = (await ask.Should().ThrowAsync<AirportsApiException>()).Which;
        refusal.StatusCode.Should().Be(status);
        refusal.Problem.Should().BeNull();
    }

    [Fact]
    public async Task A_Rejected_Question_Says_Which_Field_Was_Wrong()
    {
        _api.Respond = _ => FakeApi.Json(HttpStatusCode.BadRequest, """
            { "title": "One or more validation errors occurred.", "status": 400,
              "errors": { "question": [ "The Question field is required." ] } }
            """);

        var ask = () => AskAsync(new AskRequest(""));

        (await ask.Should().ThrowAsync<AirportsApiException>()).Which.Problem!.Errors.Should().ContainKey("question");
    }

    [Fact]
    public async Task Cancelling_Stops_A_Stream_That_Is_Still_Waiting()
    {
        _api.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new OneEventThenSilence("event: askingModel\ndata: {\"attempt\":1,\"attempts\":5}\n\n")),
        };
        using var giveUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        List<AskEvent> seen = [];

        var ask = async () =>
        {
            await foreach (var e in _api.Client().AskAsync(new AskRequest("Anything?"), Token, giveUp.Token))
            {
                seen.Add(e);
                await giveUp.CancelAsync();
            }
        };

        await ask.Should().ThrowAsync<OperationCanceledException>();
        seen.Should().ContainSingle().Which.Should().BeOfType<AskEvent.AskingModel>();
    }

    private async Task<List<AskEvent>> AskAsync(AskRequest question)
    {
        List<AskEvent> events = [];
        await foreach (var e in _api.Client().AskAsync(question, Token, TestContext.Current.CancellationToken))
        {
            events.Add(e);
        }

        return events;
    }
}
