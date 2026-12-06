namespace AirportsAi.Client;

/// <summary>
/// The API's explanation of a refusal or failure, as problem details: a title, the HTTP status,
/// a detail fit to show, and for a rejected request, what was wrong with each field.
/// </summary>
public sealed record ApiProblem(
    string? Title,
    int? Status,
    string? Detail,
    IReadOnlyDictionary<string, string[]>? Errors = null);
