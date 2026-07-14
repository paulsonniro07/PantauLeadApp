using MediatR;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Features.Leads.Commands;
using PantauLead.Application.Features.Leads.Queries;
using PantauLead.Domain.Common;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("api/leads")]
public class LeadsController : ControllerBase
{
    private readonly IMediator _mediator;

    public LeadsController(IMediator mediator) => _mediator = mediator;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLeadCommand command)
    {
        var result = await _mediator.Send(command);
        return Created($"/api/leads/{result.Id}", result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaginationFilter filter,
        [FromQuery] string? stage,
        [FromQuery] string? source)
        => Ok(await _mediator.Send(new GetLeadsQuery(filter, stage, source)));

    [HttpPatch("{id:guid}/stage")]
    public async Task<IActionResult> UpdateStage(Guid id, [FromBody] UpdateStageBody body)
    {
        var result = await _mediator.Send(new UpdateLeadStageCommand(id, body.Stage));
        return Ok(result);
    }

    [HttpPost("{id:guid}/deal")]
    public async Task<IActionResult> CreateDeal(Guid id, [FromBody] CreateDealBody body)
    {
        var dealId = await _mediator.Send(new CreateDealCommand(id, body.SalePrice, body.Margin));
        return Created($"/api/deals/{dealId}", new { Id = dealId });
    }
}

public record UpdateStageBody(string Stage);

public record CreateDealBody(decimal SalePrice, decimal Margin);