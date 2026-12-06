using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class GetAirportsByCodeQueryValidator : AbstractValidator<GetAirportsByCodeQuery>
{
    public GetAirportsByCodeQueryValidator()
    {
        RuleFor(q => q.Code).IsCode(CodeRules.AirportCodeLength);
    }
}
