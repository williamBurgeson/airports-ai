using AirportsAi.Application.Validation;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class SearchTerritoriesQueryValidator : AbstractValidator<SearchTerritoriesQuery>
{
    public SearchTerritoriesQueryValidator()
    {
        RuleFor(q => q.Criteria).NotNull().SetValidator(new TerritorySearchCriteriaValidator());
        RuleForEach(q => q.Sort).IsKnownSortKey();
        RuleFor(q => q.Page!).SetValidator(new PageRequestValidator()).When(q => q.Page is not null);
    }
}
