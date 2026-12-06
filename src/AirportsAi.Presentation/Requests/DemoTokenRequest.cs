namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Body of <c>POST /api/demo/token</c>: which demo user to sign in as, for example "alice" or "bob".
/// </summary>
public sealed record DemoTokenRequest(string User);
