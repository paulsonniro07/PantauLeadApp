using MediatR;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Features.TrackedLinks.Commands;
using PantauLead.Application.Features.TrackedLinks.Queries;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("api")]
public class TrackedLinksController : ControllerBase
{
    private readonly IMediator _mediator;

    public TrackedLinksController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// POST /api/campaigns/{id}/tracked-links — generates a tracked link with slug
    /// </summary>
    [HttpPost("campaigns/{campaignId:guid}/tracked-links")]
    public async Task<IActionResult> Create(Guid campaignId, [FromBody] CreateTrackedLinkRequest request)
    {
        var result = await _mediator.Send(new CreateTrackedLinkCommand(campaignId, request.SalesRepId));
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        return Created($"/api/tracked-links/{result.Id}", new
        {
            result.Id,
            result.Slug,
            ShareableUrl = $"{baseUrl}/r/{result.Slug}"
        });
    }

    /// <summary>
    /// GET /api/tracked-links?salesRepId= — list tracked links, optionally filtered by sales rep
    /// </summary>
    [HttpGet("tracked-links")]
    public async Task<IActionResult> GetAll([FromQuery] Guid? salesRepId)
        => Ok(await _mediator.Send(new GetTrackedLinksQuery(salesRepId)));
}

public record CreateTrackedLinkRequest(Guid SalesRepId);