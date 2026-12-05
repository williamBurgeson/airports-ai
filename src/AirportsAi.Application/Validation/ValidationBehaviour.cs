using AirportsAi.Application.Errors;
using FluentResults;
using FluentValidation;
using MediatR;

namespace AirportsAi.Application.Validation;

/// <summary>
/// Runs every validator for the request before its handler. If any rule fails, the handler is not
/// called and the result carries a <see cref="ValidationError"/> listing the failures.
/// </summary>
public sealed class ValidationBehaviour<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : ResultBase<TResponse>, new()
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors.Select(e => new ValidationFailure(e.PropertyName, e.ErrorMessage)));
        }

        if (failures.Count == 0)
        {
            return await next(cancellationToken);
        }

        var response = new TResponse();
        response.WithError(new ValidationError(failures));
        return response;
    }
}
