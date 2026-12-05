namespace AirportsAi.Application.Errors;

public sealed record ValidationFailure(string PropertyName, string Message);
