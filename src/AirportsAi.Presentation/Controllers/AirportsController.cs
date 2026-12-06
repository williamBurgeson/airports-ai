using AirportsAi.Application.Paging;
using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Presentation.Requests;
using AirportsAi.Presentation.Responses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Presentation.Controllers;

[ApiController]
[Authorize]
[Route("api/airports")]
[Produces("application/json")]
public sealed class AirportsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Search airports. Filters left out do not filter; values of one filter are alternatives,
    /// and different filters must all match.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<AirportDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search([FromQuery] AirportSearchRequest request, CancellationToken cancellationToken)
    {
        var query = request.ToQuery();
        if (query.IsFailed)
        {
            return this.FromErrors(query.Errors);
        }

        return this.ToResponse(await sender.Send(query.Value, cancellationToken), page => Ok(page));
    }

    /// <summary>
    /// Airports nearest a point first, with their distance from it.
    /// </summary>
    [HttpGet("near")]
    [ProducesResponseType<PagedResult<AirportWithDistanceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Near([FromQuery] AirportNearRequest request, CancellationToken cancellationToken)
    {
        var query = request.ToQuery();
        if (query.IsFailed)
        {
            return this.FromErrors(query.Errors);
        }

        return this.ToResponse(await sender.Send(query.Value, cancellationToken), page => Ok(page));
    }

    /// <summary>
    /// The airports with the code: usually one, but the data has a few codes shared by two airports.
    /// </summary>
    [HttpGet("{code}")]
    [ProducesResponseType<IReadOnlyList<AirportDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken) =>
        this.ToResponse(
            await sender.Send(new GetAirportsByCodeQuery(code), cancellationToken),
            airports => airports.Count == 0
                ? this.NotFoundProblem($"No airport has the code '{code}'.")
                : Ok(airports));
}
