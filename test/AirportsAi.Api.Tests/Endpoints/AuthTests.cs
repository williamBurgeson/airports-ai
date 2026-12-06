using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Contracts.Auth;
using AirportsAi.Presentation.Responses;
using AwesomeAssertions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AirportsAi.Api.Tests.Endpoints;

public class AuthTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Theory]
    [InlineData(AirportsAiApiFactory.Alice, "booker")]
    [InlineData(AirportsAiApiFactory.Bob, "viewer")]
    public async Task The_Token_Endpoint_Signs_In_A_Demo_User_Without_A_Password(string user, string role)
    {
        using var response = await api.RequestTokenAsync(user);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = await response.Content.ReadFromJsonAsync<DemoTokenResponse>(AirportsAiApiFactory.Json, TestContext.Current.CancellationToken);
        token!.TokenType.Should().Be("Bearer");
        token.User.Should().Be(user);
        token.Role.Should().Be(role);
        new JsonWebToken(token.AccessToken).GetClaim("role").Value.Should().Be(role, "the role travels in the token itself");
    }

    [Theory]
    [InlineData(null, "airports-ai-api")]
    [InlineData("api", "airports-ai-api")]
    [InlineData("mcp", "airports-ai-mcp")]
    public async Task The_Token_Endpoint_Issues_A_Token_For_The_Requested_Audience(string? audience, string expected)
    {
        using var response = await api.RequestTokenAsync(AirportsAiApiFactory.Alice, audience);

        var token = await response.Content.ReadFromJsonAsync<DemoTokenResponse>(AirportsAiApiFactory.Json, TestContext.Current.CancellationToken);
        token!.Audience.Should().Be(expected);
        new JsonWebToken(token.AccessToken).Audiences.Should().Equal(expected);
    }

    [Fact]
    public async Task The_Token_Endpoint_Rejects_An_Unknown_Audience() =>
        (await (await api.RequestTokenAsync(AirportsAiApiFactory.Alice, "elsewhere")).ShouldBeValidationProblemAsync())
            .Should().Equal("audience");

    [Fact]
    public async Task The_Rest_Api_Refuses_A_Token_For_The_Mcp_Server() =>
        (await api.GetWithTokenAsync("/api/airports", await api.TokenForAsync(AirportsAiApiFactory.Alice, AirportsAiApiFactory.McpAudience)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized, "a token for the MCP server is not a token for the REST API");

    [Fact]
    public async Task The_Token_Endpoint_Rejects_An_Unknown_User() =>
        (await (await api.RequestTokenAsync("mallory")).ShouldBeValidationProblemAsync())
            .Should().Equal("user");

    [Theory]
    [InlineData("/api/airports")]
    [InlineData("/api/territories")]
    [InlineData("/api/continents")]
    public async Task The_Api_Refuses_A_Request_Without_A_Token(string url) =>
        (await api.GetAsync(url, user: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task The_Api_Refuses_A_Token_Signed_With_Another_Key() =>
        (await api.GetWithTokenAsync("/api/airports", Token("a-different-key-that-the-api-does-not-know", DateTime.UtcNow.AddHours(1))))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task The_Api_Refuses_An_Expired_Token() =>
        (await api.GetWithTokenAsync("/api/airports", Token(AirportsAiApiFactory.SigningKey, DateTime.UtcNow.AddMinutes(-5))))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task The_Api_Accepts_A_Token_It_Signed_Itself() =>
        (await api.GetWithTokenAsync("/api/airports", Token(AirportsAiApiFactory.SigningKey, DateTime.UtcNow.AddHours(1))))
            .StatusCode.Should().Be(HttpStatusCode.OK);

    [Theory]
    [InlineData("/health")]
    [InlineData("/openapi/v1.json")]
    public async Task Health_And_The_Api_Document_Need_No_Token(string url) =>
        (await api.GetAsync(url, user: null)).StatusCode.Should().Be(HttpStatusCode.OK);

    [Fact]
    public async Task A_Viewer_Reads_Everything_A_Booker_Does()
    {
        var asViewer = await api.GetJsonAsync<PagedResult<AirportDto>>("/api/airports", AirportsAiApiFactory.Bob);
        var asBooker = await api.GetJsonAsync<PagedResult<AirportDto>>("/api/airports", AirportsAiApiFactory.Alice);

        asViewer.TotalCount.Should().Be(2948).And.Be(asBooker.TotalCount);
    }

    [Theory]
    [InlineData(AirportsAiApiFactory.Alice, "Alice", "booker")]
    [InlineData(AirportsAiApiFactory.Bob, "Bob", "viewer")]
    public async Task Me_Says_Who_The_Token_Belongs_To(string user, string name, string role) =>
        (await api.GetJsonAsync<DemoMeResponse>("/api/demo/me", user))
            .Should().Be(new DemoMeResponse(user, name, role));

    [Fact]
    public async Task A_Booker_Passes_The_Booker_Check() =>
        (await api.GetAsync("/api/demo/booker-check", AirportsAiApiFactory.Alice)).StatusCode.Should().Be(HttpStatusCode.OK);

    [Fact]
    public async Task A_Viewer_Is_Forbidden_From_The_Booker_Check() =>
        (await api.GetAsync("/api/demo/booker-check", AirportsAiApiFactory.Bob)).StatusCode
            .Should().Be(HttpStatusCode.Forbidden, "Bob is signed in, so not 401, but his role does not allow it");

    [Theory]
    [InlineData("/api/demo/me")]
    [InlineData("/api/demo/booker-check")]
    public async Task The_Demo_Identity_Endpoints_Refuse_A_Request_Without_A_Token(string url) =>
        (await api.GetAsync(url, user: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task The_Api_Document_Offers_A_Bearer_Token_For_The_Secured_Endpoints()
    {
        var document = await (await api.GetAsync("/openapi/v1.json", user: null)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        document.Should().Contain("\"securitySchemes\"").And.Contain("\"scheme\": \"bearer\"");
    }

    // A token shaped like the demo issuer's, with the given key and expiry.
    private static string Token(string signingKey, DateTime expires) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "airports-ai-demo",
            Audience = "airports-ai-api",
            Subject = new ClaimsIdentity([new Claim("sub", "alice"), new Claim("role", "booker")]),
            NotBefore = expires.AddHours(-2),
            IssuedAt = expires.AddHours(-2),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256),
        });
}
