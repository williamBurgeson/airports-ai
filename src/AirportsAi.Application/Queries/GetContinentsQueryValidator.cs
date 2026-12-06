using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class GetContinentsQueryValidator : AbstractValidator<GetContinentsQuery>
{
    public GetContinentsQueryValidator()
    {
        RuleForEach(q => q.Sort).IsKnownSortKey();
        RuleFor(q => q.Page!).SetValidator(new PageRequestValidator()).When(q => q.Page is not null);
    }
}
