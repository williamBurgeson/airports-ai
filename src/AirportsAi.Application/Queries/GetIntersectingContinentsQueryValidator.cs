using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class GetIntersectingContinentsQueryValidator : AbstractValidator<GetIntersectingContinentsQuery>
{
    public GetIntersectingContinentsQueryValidator()
    {
        RuleFor(q => q.Box).SetValidator(new GeoBoxValidator());
    }
}
