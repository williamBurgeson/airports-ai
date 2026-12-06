using AirportsAi.Application.Validation;
using AirportsAi.Domain.Geography;
using FluentValidation;

namespace AirportsAi.Application.Queries;

public sealed class SearchAirportsNearQueryValidator : AbstractValidator<SearchAirportsNearQuery>
{
    public SearchAirportsNearQueryValidator()
    {
        RuleFor(q => q.Centre).SetValidator(new GeoPointValidator());
        RuleFor(q => q.Radius).GreaterThan(0).When(q => q.Radius.HasValue);
        RuleFor(q => q.Unit).IsInEnum().NotEqual(DistanceUnit.Unknown);
        RuleFor(q => q.Criteria).NotNull().SetValidator(new AirportSearchCriteriaValidator());
        RuleFor(q => q.Page!).SetValidator(new PageRequestValidator()).When(q => q.Page is not null);
    }
}
