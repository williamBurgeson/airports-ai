using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class GetTerritoryQueryValidator : AbstractValidator<GetTerritoryQuery>
{
    public GetTerritoryQueryValidator()
    {
        RuleFor(q => q.Code).IsCode(CodeRules.TerritoryCodeLength);
    }
}
