using AirportsAi.Application.Ai;
using AirportsAi.Infrastructure.Ai;
using AwesomeAssertions;
using Google.GenAI;
using Microsoft.Extensions.AI;

namespace AirportsAi.Infrastructure.Tests.Ai;

/// <summary>
/// Calls moving from the main model to the fallback when the main one is over a usage limit.
/// </summary>
public class OverflowChatClientTests
{
    private static readonly AiCallSettings NoPauses = new(3, TimeSpan.FromSeconds(30), TimeSpan.Zero, TimeSpan.FromSeconds(60), TimeSpan.Zero);

    [Fact]
    public async Task The_Main_Model_Answers_When_It_Can()
    {
        var main = new StubModel("main");
        var fallback = new StubModel("fallback");

        var response = await Overflow(main, fallback).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("main");
        fallback.Calls.Should().Be(0);
    }

    [Fact]
    public async Task A_Main_Model_Over_A_Limit_Hands_The_Call_To_The_Fallback()
    {
        var main = new StubModel(failure: new AiUnavailableException("Over the limit.", isOverLimit: true));
        var fallback = new StubModel("fallback");

        var response = await Overflow(main, fallback).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("fallback");
    }

    [Fact]
    public async Task Any_Other_Failure_Is_Reported_Rather_Than_Tried_Elsewhere()
    {
        var main = new StubModel(failure: new AiUnavailableException("The AI model did not answer within 30 seconds."));
        var fallback = new StubModel("fallback");

        var call = () => Overflow(main, fallback).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("*30 seconds*");
        fallback.Calls.Should().Be(0);
    }

    [Fact]
    public async Task When_Every_Model_Is_Over_A_Limit_The_Last_Ones_Reason_Is_Reported()
    {
        var main = new StubModel(failure: new AiUnavailableException("Main over the limit.", isOverLimit: true));
        var fallback = new StubModel(failure: new AiUnavailableException("Fallback over the limit.", isOverLimit: true));

        var call = () => Overflow(main, fallback).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("Fallback over the limit.");
    }

    [Fact]
    public async Task Once_Google_Ends_The_Main_Models_Day_Later_Calls_Go_Straight_To_The_Fallback()
    {
        var main = new StubModel(failure: new ClientError(QuotaRefusalTests.DailyLimitMessage, 429, "RESOURCE_EXHAUSTED", null!));
        var fallback = new StubModel("fallback");
        var overflow = Overflow(Guarded(main, waitOutShortRefusals: false), Guarded(fallback, waitOutShortRefusals: true));

        await overflow.GetResponseAsync("first", cancellationToken: TestContext.Current.CancellationToken);
        var second = await overflow.GetResponseAsync("second", cancellationToken: TestContext.Current.CancellationToken);

        second.Text.Should().Be("fallback");
        main.Calls.Should().Be(1, "after its daily limit the main model is not called again today");
        fallback.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_Per_Minute_Refusal_Hands_Over_At_Once_Without_Ending_The_Main_Models_Day()
    {
        var main = new StubModel(
            failure: new ClientError(QuotaRefusalTests.PerMinuteLimitMessage("20s"), 429, "RESOURCE_EXHAUSTED", null!),
            failuresBeforeAnswering: 1,
            answer: "main");
        var fallback = new StubModel("fallback");
        var overflow = Overflow(Guarded(main, waitOutShortRefusals: false), Guarded(fallback, waitOutShortRefusals: true));

        var first = await overflow.GetResponseAsync("first", cancellationToken: TestContext.Current.CancellationToken);
        var second = await overflow.GetResponseAsync("second", cancellationToken: TestContext.Current.CancellationToken);

        first.Text.Should().Be("fallback", "the main model asked for a 20 second wait, which the fallback saves");
        second.Text.Should().Be("main", "a per-minute limit passes, so the main model is tried again");
    }

    private static OverflowChatClient Overflow(params IChatClient[] models) => new(models);

    private static GuardedChatClient Guarded(IChatClient model, bool waitOutShortRefusals) =>
        new(model, new AiCallBudget(100, TimeProvider.System), NoPauses with { WaitOutShortRefusals = waitOutShortRefusals });

    // A model that fails a set number of times, or always, then answers with a fixed text.
    private sealed class StubModel(string answer = "ok", Exception? failure = null, int failuresBeforeAnswering = int.MaxValue) : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Calls++;
            return failure is not null && Calls <= failuresBeforeAnswering
                ? Task.FromException<ChatResponse>(failure)
                : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
