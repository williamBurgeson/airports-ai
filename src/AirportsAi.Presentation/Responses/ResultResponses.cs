using AirportsAi.Application.Errors;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirportsAi.Presentation.Responses;

/// <summary>
/// Turns query results into HTTP responses, in one place: success through the given response,
/// validation errors as a 400 listing each problem against the query parameter it concerns, not-found errors as a 404, anything else as a 500.
/// </summary>
public static class ResultResponses
{
    public static IActionResult ToResponse<T>(this ControllerBase controller, Result<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value) : controller.FromErrors(result.Errors);

    public static IActionResult FromErrors(this ControllerBase controller, IEnumerable<IError> errors)
    {
        var errorList = errors.ToList();

        var failures = errorList.OfType<ValidationError>().SelectMany(e => e.Failures).ToList();
        if (failures.Count > 0)
        {
            // A fresh ModelState, so the keys are the parameter names rather than the casing model
            // binding recorded, and the response has the same shape as ASP.NET's own 400s.
            var modelState = new ModelStateDictionary();
            foreach (var failure in failures)
            {
                modelState.AddModelError(ParameterNames.ForPath(failure.PropertyName), failure.Message);
            }

            return controller.ValidationProblem(modelState);
        }

        if (errorList.OfType<NotFoundError>().FirstOrDefault() is { } notFound)
        {
            return controller.NotFoundProblem(notFound.Message);
        }

        return controller.Problem(
            detail: string.Join(" ", errorList.Select(e => e.Message)),
            statusCode: StatusCodes.Status500InternalServerError);
    }

    public static IActionResult NotFoundProblem(this ControllerBase controller, string detail) =>
        controller.Problem(detail: detail, statusCode: StatusCodes.Status404NotFound, title: "Not found");
}
