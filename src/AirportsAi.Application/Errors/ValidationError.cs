using FluentResults;

namespace AirportsAi.Application.Errors;

/// <summary>
/// The request was rejected before it reached a handler. <see cref="Failures"/> lists each
/// problem against the property it concerns.
/// </summary>
public sealed class ValidationError(IReadOnlyList<ValidationFailure> failures)
    : Error("The request is not valid.")
{
    public IReadOnlyList<ValidationFailure> Failures { get; } = failures;
}
