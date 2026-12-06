using System.Net;

namespace AirportsAi.Client;

/// <summary>
/// The API refused a request: for example 401 (sign in again), 429 (asking too often) or 400
/// (the request was not valid). <see cref="Problem"/> says why, when the API said.
/// </summary>
public sealed class AirportsApiException(HttpStatusCode statusCode, ApiProblem? problem)
    : Exception(problem?.Detail ?? problem?.Title ?? $"The Airports AI API answered {(int)statusCode} {statusCode}.")
{
    public HttpStatusCode StatusCode { get; } = statusCode;

    public ApiProblem? Problem { get; } = problem;
}
