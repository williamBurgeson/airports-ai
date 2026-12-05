using FluentValidation;

namespace AirportsAi.Application.Validation;

/// <summary>
/// Rules for the letter codes: airports have three letters, territories and continents two.
/// </summary>
public static class CodeRules
{
    public const int AirportCodeLength = 3;

    public const int TerritoryCodeLength = 2;

    public const int ContinentCodeLength = 2;

    public static IRuleBuilderOptions<T, string> IsCode<T>(this IRuleBuilder<T, string> rule, int length) =>
        rule.NotEmpty()
            .Must(code => code.Trim().Length == length && code.Trim().All(char.IsAsciiLetter))
            .WithMessage($"'{{PropertyName}}' must be {length} letters.");
}
