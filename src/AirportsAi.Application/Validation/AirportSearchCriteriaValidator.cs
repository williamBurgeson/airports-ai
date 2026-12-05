using AirportsAi.Application.ReadRepositories;
using FluentValidation;

namespace AirportsAi.Application.Validation;

public sealed class AirportSearchCriteriaValidator : AbstractValidator<AirportSearchCriteria>
{
    public const int MaxNameLength = 100;

    public AirportSearchCriteriaValidator()
    {
        RuleForEach(c => c.AirportCodes).IsCode(CodeRules.AirportCodeLength);
        RuleForEach(c => c.TerritoryCodes).IsCode(CodeRules.TerritoryCodeLength);
        RuleForEach(c => c.ContinentCodes).IsCode(CodeRules.ContinentCodeLength);
        RuleFor(c => c.Box!.Value)
            .SetValidator(new GeoBoxValidator())
            .OverridePropertyName(nameof(AirportSearchCriteria.Box))
            .When(c => c.Box.HasValue);
        RuleFor(c => c.NameContains).MaximumLength(MaxNameLength);
    }
}
