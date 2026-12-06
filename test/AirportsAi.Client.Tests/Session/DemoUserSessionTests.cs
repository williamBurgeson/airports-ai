using AirportsAi.Client.Session;
using AirportsAi.Client.Tests.Fakes;
using AwesomeAssertions;

namespace AirportsAi.Client.Tests.Session;

public class DemoUserSessionTests
{
    private readonly SettableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));
    private readonly InMemoryTokenStore _store = new();
    private readonly ScriptedApi _api;
    private readonly DemoUserSession _session;

    public DemoUserSessionTests()
    {
        _api = new ScriptedApi(_clock);
        _session = new DemoUserSession(_api, _store, _clock);
    }

    [Fact]
    public async Task Signs_In_As_Alice_Unless_Told_Otherwise() =>
        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-1");

    [Fact]
    public async Task Keeps_The_Token_While_It_Is_Good()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);
        _clock.Now = _clock.Now.AddMinutes(30);

        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-1");
        _api.SignIns.Should().Be(1);
    }

    [Fact]
    public async Task Signs_In_Again_Shortly_Before_The_Token_Expires()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);
        _clock.Now = _clock.Now.AddMinutes(59.5);

        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
    }

    [Fact]
    public async Task Signs_In_Again_Once_The_Token_Is_Forgotten()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);

        await _session.ForgetTokenAsync(TestContext.Current.CancellationToken);

        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
        (await _store.LoadAsync(TestContext.Current.CancellationToken))!.AccessToken.Should().Be("token-2");
    }

    [Fact]
    public async Task Keeps_The_Token_It_Signs_In_With()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);

        (await _store.LoadAsync(TestContext.Current.CancellationToken))!.AccessToken.Should().Be("token-1");
    }

    [Fact]
    public async Task A_Kept_Token_Is_Used_Without_Signing_In_After_A_Restart()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);
        var afterRestart = new DemoUserSession(_api, _store, _clock);

        (await afterRestart.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-1");
        _api.SignIns.Should().Be(1);
    }

    [Fact]
    public async Task A_Kept_Token_That_Has_Expired_Is_Replaced()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);
        _clock.Now = _clock.Now.AddHours(2);
        var afterRestart = new DemoUserSession(_api, _store, _clock);

        (await afterRestart.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
    }

    [Fact]
    public async Task A_Kept_Token_For_Another_User_Is_Replaced()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);
        var afterRestart = new DemoUserSession(_api, _store, _clock) { User = "bob" };

        (await afterRestart.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
    }

    [Fact]
    public async Task Forgetting_Clears_The_Kept_Token()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);

        await _session.ForgetTokenAsync(TestContext.Current.CancellationToken);

        (await _store.LoadAsync(TestContext.Current.CancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task Signs_In_Again_As_Another_User()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);

        _session.User = "bob";

        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
    }
}
