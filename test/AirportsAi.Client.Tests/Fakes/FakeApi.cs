using System.Net;
using System.Text;

namespace AirportsAi.Client.Tests.Fakes;

/// <summary>
/// Stands in for the API over HTTP: answers every request with the response it is given, and
/// keeps the last request, with its body, for the test to look at.
/// </summary>
public sealed class FakeApi : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.NotFound);

    public HttpRequestMessage? LastRequest { get; private set; }

    public string? LastRequestBody { get; private set; }

    public AirportsApiClient Client() =>
        new(new HttpClient(this) { BaseAddress = new Uri("https://api.test/") });

    /// <summary>
    /// A 200 carrying server-sent events, written as the API writes them.
    /// </summary>
    public static HttpResponseMessage Stream(params (string Type, string Data)[] events) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                string.Concat(events.Select(e => $"event: {e.Type}\ndata: {e.Data}\n\n")),
                Encoding.UTF8,
                "text/event-stream"),
        };

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        return Respond(request);
    }
}
