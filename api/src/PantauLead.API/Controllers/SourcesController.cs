using MediatR;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Features.Sources.Commands;
using PantauLead.Application.Features.Sources.Queries;
using PantauLead.Domain.Common;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("api/sources")]
public class SourcesController : ControllerBase
{
    private readonly IMediator _mediator;

    public SourcesController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationFilter filter)
        => Ok(await _mediator.Send(new GetSourcesQuery(filter)));

    [HttpGet("dropdown")]
    public async Task<IActionResult> Dropdown([FromQuery] string? keyword)
    {
        var result = await _mediator.Send(new GetSourcesQuery(new PaginationFilter { PageNumber = 1, PageSize = 50 }));
        var items = result.Data.Select(s => new { id = s.Id, label = s.Name }).ToList();
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSourceCommand command)
    {
        var result = await _mediator.Send(command);
        return Created($"/api/sources/{result.Id}", result);
    }
}