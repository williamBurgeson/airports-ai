using AirportsAi.Application.Sorting;
using FluentValidation;

namespace AirportsAi.Application.Validation;

public static class SortRules
{
    public static IRuleBuilderOptions<T, SortKey<TField>> IsKnownSortKey<T, TField>(this IRuleBuilder<T, SortKey<TField>> rule)
        where TField : struct, Enum =>
        rule.Must(key => Enum.IsDefined(key.Field) && Enum.IsDefined(key.Direction))
            .WithMessage("'{PropertyName}' must name a known field and direction.");
}
