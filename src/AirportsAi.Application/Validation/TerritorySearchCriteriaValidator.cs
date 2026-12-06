using AirportsAi.Application.ReadRepositories;
using FluentValidation;

namespace AirportsAi.Application.Validation;

public sealed class TerritorySearchCriteriaValidator : AbstractValidator<TerritorySearchCriteria>
{
    public const int MaxNameLength = 100;

    public TerritorySearchCriteriaValidator()
    {
        RuleForEach(c => c.TerritoryCodes).IsCode(CodeRules.TerritoryCodeLength);
        RuleForEach(c => c.ContinentCodes).IsCode(CodeRules.ContinentCodeLength);
        RuleFor(c => c.ParentTerritoryCode!)
            .IsCode(CodeRules.TerritoryCodeLength)
            .When(c => c.ParentTerritoryCode is not null);
        RuleFor(c => c.NameContains).MaximumLength(MaxNameLength);
    }
}
