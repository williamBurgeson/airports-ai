using AirportsAi.Domain.Geography;
using FluentValidation;

namespace AirportsAi.Application.Validation;

/// <summary>
/// A minimum longitude greater than the maximum is allowed: the box crosses the 180° meridian.
/// </summary>
public sealed class GeoBoxValidator : AbstractValidator<GeoBox>
{
    public GeoBoxValidator()
    {
        RuleFor(b => b.MinLatitude).InclusiveBetween(-90, 90);
        RuleFor(b => b.MaxLatitude).InclusiveBetween(-90, 90)
            .GreaterThanOrEqualTo(b => b.MinLatitude);
        RuleFor(b => b.MinLongitude).InclusiveBetween(-180, 180);
        RuleFor(b => b.MaxLongitude).InclusiveBetween(-180, 180);
    }
}
