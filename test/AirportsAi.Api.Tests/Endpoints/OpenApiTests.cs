using System.Text.Json;
using AirportsAi.Presentation.Requests;
using AwesomeAssertions;

namespace AirportsAi.Api.Tests.Endpoints;

public class OpenApiTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task The_Document_Describes_Every_Route()
    {
        var document = await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        string[] routes =
        [
            "/api/airports", "/api/airports/near", "/api/airports/{code}",
            "/api/territories", "/api/territories/{code}",
            "/api/continents", "/api/continents/intersecting", "/api/continents/{code}",
        ];
        foreach (var route in routes)
        {
            document.Should().Contain($"\"{route}\"");
        }
    }

    [Fact]
    public async Task The_Document_Names_Enum_Values_As_The_Api_Takes_Them() =>
        (await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("\"nauticalMiles\"");

    [Theory]
    [InlineData("/")]
    [InlineData("/health")]
    [InlineData("/ai-check")]
    [InlineData("/mcp")]
    public async Task The_Document_Leaves_Out_Endpoints_That_Are_Not_The_Api(string path) =>
        (await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().NotContain($"\"{path}\":");

    [Fact]
    public async Task The_Document_Explains_Why_It_Is_Public() =>
        (await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("This is a portfolio");

    [Fact]
    public async Task The_Document_Warns_That_Asking_Uses_A_Shared_Free_Allowance() =>
        (await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("small free daily allowance");

    [Fact]
    public async Task The_Token_Requests_Example_Works_As_It_Stands()
    {
        using var document = JsonDocument.Parse(
            await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var example = document.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty(nameof(DemoTokenRequest)).GetProperty("examples")[0];

        example.EnumerateObject().Select(p => p.Name).Should().Equal(["user"], "Swagger UI pre-fills the body with it, and a sample audience would be refused");
        example.GetProperty("user").GetString().Should().Be(AirportsAiApiFactory.Alice);
        (await api.RequestTokenAsync(example.GetProperty("user").GetString()!)).IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task The_Document_Uses_The_Scheme_The_Proxy_Says_The_Request_Arrived_With()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/openapi/v1.json");
        request.Headers.Add("X-Forwarded-Proto", "https");

        using var response = await api.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        var document = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        document.Should().Contain("\"url\": \"https://", "Render ends HTTPS at its proxy and says so in X-Forwarded-Proto");
    }

    [Theory]
    [InlineData("/scalar")]
    [InlineData("/swagger")]
    public async Task The_Browsable_Reference_Is_Served(string path) =>
        (await api.GetAsync(path)).IsSuccessStatusCode.Should().BeTrue();
}
