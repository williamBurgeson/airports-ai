using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AirportsAi.Presentation.Ask;
using AirportsAi.Presentation.Responses;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AirportsAi.Api.Tests.Endpoints;

/// <summary>
/// The limit on questions to POST /api/ask, counted per client address. The questions here are
/// empty, so they are refused as invalid without reaching the model; the limit is taken before that.
/// </summary>
public class AskRateLimitTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task An_Address_Past_Its_Limit_Is_Told_To_Slow_Down()
    {
        using var limited = LimitedToOneQuestionAMinute();
        var token = await TokenAsync(limited);

        (await AskFromAsync(limited, token, "203.0.113.1")).Should().Be(HttpStatusCode.BadRequest);
        (await AskFromAsync(limited, token, "203.0.113.1")).Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Each_Address_Has_Its_Own_Limit_Even_As_The_Same_User()
    {
        using var limited = LimitedToOneQuestionAMinute();
        var token = await TokenAsync(limited);

        (await AskFromAsync(limited, token, "203.0.113.1")).Should().Be(HttpStatusCode.BadRequest);
        (await AskFromAsync(limited, token, "203.0.113.2")).Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task An_Address_Past_Its_Daily_Limit_Is_Refused_Even_Within_Its_Minute_Limit()
    {
        using var limited = api.WithWebHostBuilder(builder => builder
            .UseSetting($"{AskOptions.SectionName}:{nameof(AskOptions.QuestionsPerMinute)}", "1000")
            .UseSetting($"{AskOptions.SectionName}:{nameof(AskOptions.QuestionsPerDay)}", "1"));
        var token = await TokenAsync(limited);

        (await AskFromAsync(limited, token, "203.0.113.1")).Should().Be(HttpStatusCode.BadRequest);
        (await AskFromAsync(limited, token, "203.0.113.1")).Should().Be(HttpStatusCode.TooManyRequests);
    }

    private WebApplicationFactory<Program> LimitedToOneQuestionAMinute() =>
        api.WithWebHostBuilder(builder => builder.UseSetting($"{AskOptions.SectionName}:{nameof(AskOptions.QuestionsPerMinute)}", "1"));

    private static async Task<string> TokenAsync(WebApplicationFactory<Program> app)
    {
        using var response = await app.CreateClient().PostAsJsonAsync(
            "/api/demo/token", new { user = AirportsAiApiFactory.Alice }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DemoTokenResponse>(
            AirportsAiApiFactory.Json, TestContext.Current.CancellationToken))!.AccessToken;
    }

    // Render's proxy says where each request came from in X-Forwarded-For, as sent here.
    private static async Task<HttpStatusCode> AskFromAsync(
        WebApplicationFactory<Program> app, string token, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(new { question = "" }) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Forwarded-For", address);

        using var response = await app.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }
}
