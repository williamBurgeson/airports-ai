using System.Net;
using AwesomeAssertions;

namespace AirportsAi.Api.Tests.Endpoints;

/// <summary>
/// Browsers ask before a page from another address calls the API (a preflight check), and read
/// the answer only if the API names that address. The web app's address is allowed; others are not.
/// </summary>
public class CorsTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task The_Web_App_May_Ask_A_Question_From_The_Browser()
    {
        using var response = await PreflightAsync(AirportsAiApiFactory.WebAppOrigin);

        response.IsSuccessStatusCode.Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(AirportsAiApiFactory.WebAppOrigin);
        response.Headers.GetValues("Access-Control-Allow-Headers").Single().ToLowerInvariant()
            .Should().Contain("authorization").And.Contain("content-type");
    }

    [Fact]
    public async Task Pages_From_Other_Addresses_May_Not()
    {
        using var response = await PreflightAsync("https://somewhere-else.test");

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task The_Web_App_May_Read_A_Response()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", AirportsAiApiFactory.WebAppOrigin);

        using var response = await api.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(AirportsAiApiFactory.WebAppOrigin);
    }

    // What a browser sends before posting a question with a token from another address.
    private async Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/ask/stream");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        return await api.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
    }
}
