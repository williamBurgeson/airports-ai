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
[Route("api/territories")]
[Produces("application/json")]
public sealed class TerritoriesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Search countries and territories.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<TerritoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search([FromQuery] TerritorySearchRequest request, CancellationToken cancellationToken)
    {
        var query = request.ToQuery();
        if (query.IsFailed)
        {
            return this.FromErrors(query.Errors);
        }

        return this.ToResponse(await sender.Send(query.Value, cancellationToken), page => Ok(page));
    }

    [HttpGet("{code}")]
    [ProducesResponseType<TerritoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken) =>
        this.ToResponse(
            await sender.Send(new GetTerritoryQuery(code), cancellationToken),
            territory => territory is null
                ? this.NotFoundProblem($"No territory has the code '{code}'.")
                : Ok(territory));
}
