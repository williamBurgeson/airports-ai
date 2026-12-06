using AirportsAi.Client.Session;
using AirportsAi.Client.Tests.Fakes;
using AwesomeAssertions;

namespace AirportsAi.Client.Tests.Session;

public class DemoUserSessionTests
{
    private readonly SettableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));
    private readonly ScriptedApi _api;
    private readonly DemoUserSession _session;

    public DemoUserSessionTests()
    {
        _api = new ScriptedApi(_clock);
        _session = new DemoUserSession(_api, _clock);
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

        _session.ForgetToken();

        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
    }

    [Fact]
    public async Task Signs_In_Again_As_Another_User()
    {
        await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken);

        _session.User = "bob";

        (await _session.GetAccessTokenAsync(TestContext.Current.CancellationToken)).Should().Be("token-2");
    }
}
