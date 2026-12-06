using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AirportsAi.Api.Tests.Fakes;
using AirportsAi.Application.Ai;
using AirportsAi.Presentation.Ask;
using AwesomeAssertions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Api.Tests.Endpoints;

/// <summary>
/// POST /api/ask/stream with a scripted model: the same chain as POST /api/ask, with each step sent
/// as a server-sent event as it happens.
/// </summary>
public class AskStreamTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task Streams_Each_Tool_Call_And_Its_Result_Then_The_Answer()
    {
        UseScript(ScriptedChatClient.CallThenAnswer(
            "extreme_airports",
            new() { ["direction"] = "north", ["count"] = 1 },
            "The most northerly airport is Alert, in Canada."));

        var events = await StreamAsync(new AskRequest("What is the most northerly airport in the world?"));

        events.Select(e => e.Type).Should().Equal(AskEventTypes.CallingTool, AskEventTypes.ToolResult, AskEventTypes.Answer);
        events[0].Data.GetProperty("tool").GetString().Should().Be("extreme_airports");
        events[1].Data.GetProperty("result").GetProperty("items")[0].GetProperty("code").GetString().Should().Be("YLT");
        events[2].Data.GetProperty("answer").GetString().Should().Be("The most northerly airport is Alert, in Canada.");
        events[2].Data.GetProperty("toolCalls").GetArrayLength().Should().Be(1, "the answer carries the same data as POST /api/ask");
    }

    [Fact]
    public async Task Streams_The_Models_Tries_And_Retries_As_They_Happen()
    {
        // Reports as the guarded Gemini client does, through the app's own progress service.
        UseScript(_ =>
        {
            var progress = api.Services.GetRequiredService<IAiProgress>();
            progress.AskingModel(1, 5);
            progress.RetryingModel(1, 5, TimeSpan.FromSeconds(1.26), "The AI model could not answer: high demand");
            progress.AskingModel(2, 5);
            return new ChatResponse(new ChatMessage(ChatRole.Assistant, "Got there."));
        });

        var events = await StreamAsync(new AskRequest("Anything?"));

        events.Select(e => e.Type).Should().Equal(
            AskEventTypes.AskingModel, AskEventTypes.RetryingModel, AskEventTypes.AskingModel, AskEventTypes.Answer);
        var retry = events[1].Data;
        retry.GetProperty("attempt").GetInt32().Should().Be(1);
        retry.GetProperty("attempts").GetInt32().Should().Be(5);
        retry.GetProperty("pauseSeconds").GetDouble().Should().Be(1.3);
        retry.GetProperty("reason").GetString().Should().Contain("high demand");
    }

    [Fact]
    public async Task Ends_With_A_Failed_Event_When_The_AI_Is_Unavailable()
    {
        UseScript(_ => throw new AiUnavailableException("Today's allowance of free AI calls has been used up."));

        var events = await StreamAsync(new AskRequest("Anything?"));

        var error = events.Should().ContainSingle().Subject;
        error.Type.Should().Be(AskEventTypes.Failed);
        error.Data.GetProperty("status").GetInt32().Should().Be(503);
        error.Data.GetProperty("detail").GetString().Should().StartWith("Today's allowance");
    }

    [Fact]
    public async Task Ends_With_A_Failed_Event_When_Something_Unexpected_Fails()
    {
        UseScript(_ => throw new InvalidOperationException("Something broke."));

        var events = await StreamAsync(new AskRequest("Anything?"));

        var error = events.Should().ContainSingle().Subject;
        error.Type.Should().Be(AskEventTypes.Failed);
        error.Data.GetProperty("status").GetInt32().Should().Be(500);
        error.Data.TryGetProperty("detail", out _).Should().BeFalse("the inner error stays in the server's log");
    }

    [Fact]
    public async Task Refuses_A_Request_Without_A_Token() =>
        (await (await api.ClientForAsync(user: null)).PostAsJsonAsync(
            "/api/ask/stream", new AskRequest("Anything?"), TestContext.Current.CancellationToken))
        .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Rejects_An_Empty_Question_Before_Streaming() =>
        (await (await api.ClientForAsync()).PostAsJsonAsync(
            "/api/ask/stream", new AskRequest(""), TestContext.Current.CancellationToken))
        .StatusCode.Should().Be(HttpStatusCode.BadRequest);

    private void UseScript(Func<IReadOnlyList<ChatMessage>, ChatResponse> script)
    {
        api.Model.Reset();
        api.Model.Script = script;
    }

    // Posts the question and reads the whole stream into its events, in order.
    private async Task<List<(string Type, JsonElement Data)>> StreamAsync(AskRequest request)
    {
        using var response = await (await api.ClientForAsync()).PostAsJsonAsync(
            "/api/ask/stream", request, TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/event-stream");

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return body.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(block =>
            {
                var lines = block.Split('\n');
                var type = lines.Single(l => l.StartsWith("event: ", StringComparison.Ordinal))["event: ".Length..];
                var data = string.Concat(lines.Where(l => l.StartsWith("data: ", StringComparison.Ordinal)).Select(l => l["data: ".Length..]));
                return (type, JsonDocument.Parse(data).RootElement.Clone());
            })
            .ToList();
    }
}
