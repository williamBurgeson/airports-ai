using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Api.Tests;

public static class ProblemResponses
{
    /// <summary>
    /// Asserts a 400 and returns the query parameters its errors name.
    /// </summary>
    public static async Task<IReadOnlyCollection<string>> ShouldBeValidationProblemAsync(this HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            AirportsAiApiFactory.Json, TestContext.Current.CancellationToken);
        return [.. problem!.Errors.Keys];
    }

    public static async Task ShouldBeNotFoundProblemAsync(this HttpResponseMessage response, string detail)
    {
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            AirportsAiApiFactory.Json, TestContext.Current.CancellationToken);
        problem!.Detail.Should().Be(detail);
    }
}
