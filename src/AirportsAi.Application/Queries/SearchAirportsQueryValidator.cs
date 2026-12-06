using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class SearchAirportsQueryValidator : AbstractValidator<SearchAirportsQuery>
{
    public SearchAirportsQueryValidator()
    {
        RuleFor(q => q.Criteria).NotNull().SetValidator(new AirportSearchCriteriaValidator());
        RuleForEach(q => q.Sort).IsKnownSortKey();
        RuleFor(q => q.Page!).SetValidator(new PageRequestValidator()).When(q => q.Page is not null);
    }
}
