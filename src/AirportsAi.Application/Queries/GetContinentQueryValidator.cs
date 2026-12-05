using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class GetContinentQueryValidator : AbstractValidator<GetContinentQuery>
{
    public GetContinentQueryValidator()
    {
        RuleFor(q => q.Code).IsCode(CodeRules.ContinentCodeLength);
    }
}
