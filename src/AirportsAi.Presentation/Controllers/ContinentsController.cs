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
[Route("api/continents")]
[Produces("application/json")]
public sealed class ContinentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ContinentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] ContinentListRequest request, CancellationToken cancellationToken)
    {
        var query = request.ToQuery();
        if (query.IsFailed)
        {
            return this.FromErrors(query.Errors);
        }

        return this.ToResponse(await sender.Send(query.Value, cancellationToken), page => Ok(page));
    }

    /// <summary>
    /// Continents whose bounding box overlaps the box.
    /// </summary>
    [HttpGet("intersecting")]
    [ProducesResponseType<IReadOnlyList<ContinentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Intersecting([FromQuery] BoxRequest request, CancellationToken cancellationToken) =>
        this.ToResponse(
            await sender.Send(new GetIntersectingContinentsQuery(request.ToBox()), cancellationToken),
            continents => Ok(continents));

    [HttpGet("{code}")]
    [ProducesResponseType<ContinentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken) =>
        this.ToResponse(
            await sender.Send(new GetContinentQuery(code), cancellationToken),
            continent => continent is null
                ? this.NotFoundProblem($"No continent has the code '{code}'.")
                : Ok(continent));
}
