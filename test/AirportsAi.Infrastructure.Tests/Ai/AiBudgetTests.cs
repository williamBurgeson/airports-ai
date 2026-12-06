using AirportsAi.Application.Ai;
using AirportsAi.Infrastructure.Ai;
using AwesomeAssertions;
using Microsoft.Extensions.AI;

namespace AirportsAi.Infrastructure.Tests.Ai;

public class AiBudgetTests
{
    [Fact]
    public void The_Budget_Allows_Its_Daily_Calls_Then_Refuses()
    {
        var budget = new AiCallBudget(2, new SettableTimeProvider(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero)));

        budget.TryTake().Should().BeTrue();
        budget.TryTake().Should().BeTrue();
        budget.TryTake().Should().BeFalse();
    }

    [Fact]
    public void The_Budget_Starts_Again_At_Midnight_Pacific_Time_As_Googles_Does()
    {
        // 23:59 on 5 December in California is 07:59 on 6 December UTC.
        var clock = new SettableTimeProvider(new DateTimeOffset(2026, 12, 6, 7, 59, 0, TimeSpan.Zero));
        var budget = new AiCallBudget(1, clock);
        budget.TryTake();

        clock.Now = clock.Now.AddMinutes(2);

        budget.TryTake().Should().BeTrue();
    }

    [Fact]
    public void The_Budget_Does_Not_Start_Again_At_Midnight_UTC()
    {
        var clock = new SettableTimeProvider(new DateTimeOffset(2026, 12, 6, 23, 59, 0, TimeSpan.Zero));
        var budget = new AiCallBudget(1, clock);
        budget.TryTake();

        clock.Now = clock.Now.AddMinutes(2);

        budget.TryTake().Should().BeFalse("it is still 6 December in California");
    }

    [Fact]
    public void Using_Up_Today_Refuses_The_Rest_Of_The_Day_Then_Starts_Again_Tomorrow()
    {
        var clock = new SettableTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        var budget = new AiCallBudget(100, clock);

        budget.UseUpToday();

        budget.TryTake().Should().BeFalse();
        clock.Now = clock.Now.AddDays(1);
        budget.TryTake().Should().BeTrue();
    }

    [Fact]
    public async Task The_Guarded_Model_Refuses_Once_The_Budget_Is_Spent_Without_Calling_The_Model()
    {
        var model = new CountingChatClient();
        var guarded = new GuardedChatClient(model, new AiCallBudget(1, TimeProvider.System));
        await guarded.GetResponseAsync("first", cancellationToken: TestContext.Current.CancellationToken);

        var second = () => guarded.GetResponseAsync("second", cancellationToken: TestContext.Current.CancellationToken);

        (await second.Should().ThrowAsync<AiUnavailableException>()).WithMessage("Today's allowance*");
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task The_Guarded_Model_Turns_A_Provider_Failure_Into_One_Readable_Exception()
    {
        var guarded = new GuardedChatClient(
            new CountingChatClient { Failure = new InvalidOperationException("This model is currently experiencing high demand.") },
            new AiCallBudget(10, TimeProvider.System));

        var call = () => guarded.GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("*high demand*");
    }

    [Fact]
    public async Task The_Stand_In_Model_Says_The_Key_Is_Missing()
    {
        var call = () => new NotConfiguredChatClient().GetResponseAsync("hello", cancellationToken: TestContext.Current.CancellationToken);

        (await call.Should().ThrowAsync<AiUnavailableException>()).WithMessage("*GEMINI_API_KEY*");
    }

    private sealed class SettableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class CountingChatClient : IChatClient
    {
        public int Calls { get; private set; }

        public Exception? Failure { get; init; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Failure is null
                ? Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")))
                : Task.FromException<ChatResponse>(Failure);
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
