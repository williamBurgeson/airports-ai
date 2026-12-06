using System.Text.Json;
using AirportsAi.Presentation.Auth;
using AwesomeAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace AirportsAi.Presentation.Tests.Auth;

public class DemoTokenExchangeTests
{
    private static readonly DemoAuthOptions Settings = new() { SigningKey = "presentation-tests-signing-key-0123456789" };
    private static readonly DemoUser Bob = new("bob", "Bob", AuthClaims.ViewerRole);

    private readonly DemoTokenIssuer _issuer = new(Options.Create(Settings), TimeProvider.System);
    private readonly DemoTokenExchange _exchange;

    public DemoTokenExchangeTests() => _exchange = new DemoTokenExchange(_issuer, Options.Create(Settings));

    [Fact]
    public async Task Exchange_Gives_A_Token_For_The_Next_Service_For_The_Same_User()
    {
        var (apiToken, _) = _issuer.Issue(Bob, Settings.Audience);

        var mcpToken = new JsonWebToken(await ExchangeAsync(apiToken, Settings.Audience, Settings.McpAudience, TokenActors.AiHost));

        mcpToken.Audiences.Should().Equal(Settings.McpAudience);
        mcpToken.Subject.Should().Be("bob");
        mcpToken.GetClaim(AuthClaims.Role).Value.Should().Be(AuthClaims.ViewerRole);
    }

    [Fact]
    public async Task Exchange_Records_The_Service_Acting_For_The_User()
    {
        var (apiToken, _) = _issuer.Issue(Bob, Settings.Audience);

        var mcpToken = new JsonWebToken(await ExchangeAsync(apiToken, Settings.Audience, Settings.McpAudience, TokenActors.AiHost));

        Actor(mcpToken).GetProperty("sub").GetString().Should().Be(TokenActors.AiHost);
    }

    [Fact]
    public async Task A_Second_Exchange_Keeps_The_Whole_Chain_Of_Actors()
    {
        var (apiToken, _) = _issuer.Issue(Bob, Settings.Audience);
        var mcpToken = await ExchangeAsync(apiToken, Settings.Audience, Settings.McpAudience, TokenActors.AiHost);

        var backToApi = new JsonWebToken(await ExchangeAsync(mcpToken, Settings.McpAudience, Settings.Audience, TokenActors.McpServer));

        var actor = Actor(backToApi);
        actor.GetProperty("sub").GetString().Should().Be(TokenActors.McpServer);
        actor.GetProperty("act").GetProperty("sub").GetString().Should().Be(TokenActors.AiHost);
        backToApi.Subject.Should().Be("bob");
    }

    [Fact]
    public async Task Exchanged_Tokens_Are_Short_Lived()
    {
        var (apiToken, _) = _issuer.Issue(Bob, Settings.Audience);

        var mcpToken = new JsonWebToken(await ExchangeAsync(apiToken, Settings.Audience, Settings.McpAudience, TokenActors.AiHost));

        (mcpToken.ValidTo - DateTime.UtcNow).Should().BeLessThanOrEqualTo(TimeSpan.FromMinutes(Settings.ExchangedTokenLifetimeMinutes));
    }

    [Fact]
    public async Task Exchange_Refuses_A_Token_For_Another_Audience()
    {
        var (mcpToken, _) = _issuer.Issue(Bob, Settings.McpAudience);

        var exchange = () => ExchangeAsync(mcpToken, Settings.Audience, Settings.McpAudience, TokenActors.AiHost);

        await exchange.Should().ThrowAsync<TokenExchangeException>("the AI host only receives tokens for the REST API");
    }

    [Fact]
    public async Task Exchange_Refuses_A_Token_Signed_With_Another_Key()
    {
        var forger = new DemoTokenIssuer(
            Options.Create(new DemoAuthOptions { SigningKey = "a-different-key-that-the-app-does-not-know" }), TimeProvider.System);
        var (forged, _) = forger.Issue(Bob, Settings.Audience);

        var exchange = () => ExchangeAsync(forged, Settings.Audience, Settings.McpAudience, TokenActors.AiHost);

        await exchange.Should().ThrowAsync<TokenExchangeException>();
    }

    private Task<string> ExchangeAsync(string token, string from, string to, string actor) =>
        _exchange.ExchangeAsync(token, from, to, actor, TestContext.Current.CancellationToken);

    private static JsonElement Actor(JsonWebToken token) =>
        token.GetPayloadValue<JsonElement>(AuthClaims.Actor);
}
