using FluentResults;

namespace AirportsAi.Application.Errors;

/// <summary>
/// Something that must exist does not. Not used for lookups by code, where absence is an answer
/// rather than an error.
/// </summary>
public sealed class NotFoundError(string what, string code) : Error($"No {what} has the code '{code}'.")
{
    public string What { get; } = what;

    public string Code { get; } = code;
}
