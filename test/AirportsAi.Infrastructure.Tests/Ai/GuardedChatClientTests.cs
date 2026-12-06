using AirportsAi.Application.Ai;
using AirportsAi.Infrastructure.Ai;
using AwesomeAssertions;
using Google.GenAI;
using Microsoft.Extensions.AI;

namespace AirportsAi.Infrastructure.Tests.Ai;

/// <summary>
/// Retries and timeouts on calls to the AI model. Pauses are zero so the tests run at once.
/// </summary>
public class GuardedChatClientTests
{
    private static readonly AiCallSettings ThreeTries = new(3, TimeSpan.FromSeconds(30), TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);

    [Fact]
    public async Task A_Busy_Model_Is_Tried_Again_And_Its_Later_Answer_Is_Returned()
    {
        var model = new ScriptedModel(Busy, Answer);

        var response = await Guarded(model).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("ok");
        model.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_Model_Still_Busy_After_Every_Try_Gives_One_Readable_Exception()
    {
        var model = new ScriptedModel(Busy, Busy, Busy, Answer);

        var call = () => Guarded(model).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("*high demand*tried 3 times*");
        model.Calls.Should().Be(3);
    }

    [Fact]
    public async Task A_Request_The_Model_Rejects_Is_Not_Tried_Again()
    {
        var model = new ScriptedModel(
            _ => throw new ClientError("API key not valid.", 400, "INVALID_ARGUMENT", null!),
            Answer);

        var call = () => Guarded(model).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("*API key not valid*");
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task A_Try_That_Takes_Too_Long_Is_Abandoned_And_Tried_Again()
    {
        var model = new ScriptedModel(Hang, Answer);
        var quickTimeout = ThreeTries with { TimeoutPerAttempt = TimeSpan.FromMilliseconds(100) };

        var response = await Guarded(model, settings: quickTimeout)
            .GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("ok");
        model.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_Model_Too_Slow_Every_Time_Says_How_Long_It_Was_Given()
    {
        var model = new ScriptedModel(Hang, Hang);
        var twoQuickTries = ThreeTries with { Attempts = 2, TimeoutPerAttempt = TimeSpan.FromMilliseconds(100) };

        var call = () => Guarded(model, settings: twoQuickTries)
            .GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("*did not answer within*tried 2 times*");
    }

    [Fact]
    public async Task Every_Try_Spends_From_The_Daily_Budget()
    {
        var model = new ScriptedModel(Busy, Busy, Answer);

        var call = () => Guarded(model, budget: 2).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("Today's allowance*");
        model.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_Caller_Who_Gives_Up_Is_Not_Kept_Waiting_By_Retries()
    {
        using var callerGivesUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var model = new ScriptedModel(_ =>
        {
            callerGivesUp.Cancel();
            throw new OperationCanceledException(callerGivesUp.Token);
        }, Answer);

        var call = () => Guarded(model).GetResponseAsync("hello", cancellationToken: callerGivesUp.Token);

        await call.Should().ThrowAsync<OperationCanceledException>();
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task A_Daily_Limit_Is_Not_Tried_Again_And_Ends_Todays_Budget()
    {
        var model = new ScriptedModel(
            _ => throw new ClientError(QuotaRefusalTests.DailyLimitMessage, 429, "RESOURCE_EXHAUSTED", null!),
            Answer);
        var budget = new AiCallBudget(100, TimeProvider.System);

        var call = () => new GuardedChatClient(model, budget, ThreeTries)
            .GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).Which.IsOverLimit.Should().BeTrue();
        model.Calls.Should().Be(1);
        budget.TryTake().Should().BeFalse("Google's day is over, so ours is too");
    }

    [Fact]
    public async Task A_Short_Wait_Google_Asks_For_Is_Waited_Out_Then_Tried_Again()
    {
        var model = new ScriptedModel(
            _ => throw new ClientError(QuotaRefusalTests.PerMinuteLimitMessage("0.05s"), 429, "RESOURCE_EXHAUSTED", null!),
            Answer);

        var response = await Guarded(model, settings: ThreeTries with { MaxPause = TimeSpan.FromSeconds(1) })
            .GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("ok");
        model.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_Model_With_A_Fallback_Hands_Over_A_Short_Refusal_Instead_Of_Waiting()
    {
        var model = new ScriptedModel(
            _ => throw new ClientError(QuotaRefusalTests.PerMinuteLimitMessage("0.05s"), 429, "RESOURCE_EXHAUSTED", null!),
            Answer);
        var settings = ThreeTries with { MaxPause = TimeSpan.FromSeconds(1), WaitOutShortRefusals = false };

        var call = () => Guarded(model, settings: settings).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).Which.IsOverLimit.Should().BeTrue();
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task A_Spent_Budget_Is_Over_A_Limit()
    {
        var call = () => Guarded(new ScriptedModel(Answer), budget: 0)
            .GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).Which.IsOverLimit.Should().BeTrue();
    }

    [Fact]
    public async Task A_Busy_Model_Is_Not_Over_A_Limit()
    {
        var call = () => Guarded(new ScriptedModel(Busy, Busy, Busy)).GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).Which.IsOverLimit.Should().BeFalse("another model's limits would not help");
    }

    [Fact]
    public async Task A_Wait_Longer_Than_The_Longest_Pause_Is_Not_Waited_Out()
    {
        var model = new ScriptedModel(
            _ => throw new ClientError(QuotaRefusalTests.PerMinuteLimitMessage("120s"), 429, "RESOURCE_EXHAUSTED", null!),
            Answer);

        var call = () => Guarded(model, settings: ThreeTries with { MaxPause = TimeSpan.FromSeconds(60) })
            .GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        await call.Should().ThrowAsync<AiUnavailableException>();
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Each_Try_And_Retry_Is_Reported_As_Progress()
    {
        var progress = new RecordingProgress();
        var guarded = new GuardedChatClient(
            new ScriptedModel(Busy, Answer), new AiCallBudget(100, TimeProvider.System), ThreeTries, progress: progress);

        await guarded.GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        progress.Reports.Should().Equal("asking 1 of 3", "retrying after 1 of 3: high demand", "asking 2 of 3");
    }

    [Fact]
    public void The_Default_Pauses_Double_From_One_Second_With_Up_To_A_Second_Added()
    {
        double[] lowest = [1, 2, 4, 8];

        for (var retry = 1; retry <= lowest.Length; retry++)
        {
            AiCallSettings.Default.PauseBefore(retry).TotalSeconds.Should().BeInRange(lowest[retry - 1], lowest[retry - 1] + 1);
        }
    }

    [Fact]
    public void A_Pause_Never_Exceeds_The_Maximum() =>
        AiCallSettings.Default.PauseBefore(20).Should().Be(TimeSpan.FromSeconds(60));

    private static GuardedChatClient Guarded(ScriptedModel model, int budget = 100, AiCallSettings? settings = null) =>
        new(model, new AiCallBudget(budget, TimeProvider.System), settings ?? ThreeTries);

    private static Task<ChatResponse> Busy(CancellationToken _) =>
        throw new ServerError("This model is currently experiencing high demand.", 503, "UNAVAILABLE", null!);

    private static Task<ChatResponse> Answer(CancellationToken _) =>
        Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

    private static async Task<ChatResponse> Hang(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Unreachable.");
    }

    // Progress reports as short lines, in order.
    private sealed class RecordingProgress : IAiProgress
    {
        public List<string> Reports { get; } = [];

        public void AskingModel(int attempt, int attempts) => Reports.Add($"asking {attempt} of {attempts}");

        public void RetryingModel(int attempt, int attempts, TimeSpan pause, string reason) =>
            Reports.Add($"retrying after {attempt} of {attempts}: {(reason.Contains("high demand") ? "high demand" : reason)}");
    }

    // A model that answers each call with the next step of its script.
    private sealed class ScriptedModel(params Func<CancellationToken, Task<ChatResponse>>[] steps) : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            steps[Calls++](cancellationToken);

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
