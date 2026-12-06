namespace AirportsAi.Presentation.Responses;

/// <summary>
/// Who the token in the request belongs to.
/// </summary>
public sealed record DemoMeResponse(string User, string Name, string Role);
