using MediatR;
using Microsoft.AspNetCore.Mvc;
using PantauLead.Application.Common.Exceptions;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Features.Campaigns.Commands;
using PantauLead.Application.Features.Campaigns.Queries;
using PantauLead.Domain.Common;
using PantauLead.Domain.Entities;

namespace PantauLead.API.Controllers;

[ApiController]
[Route("api/campaigns")]
public class CampaignsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IGenericRepository<Campaign> _campaignRepository;

    public CampaignsController(IMediator mediator, IGenericRepository<Campaign> campaignRepository)
    {
        _mediator = mediator;
        _campaignRepository = campaignRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationFilter filter)
        => Ok(await _mediator.Send(new GetCampaignsQuery(filter)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCampaignCommand command)
    {
        var result = await _mediator.Send(command);
        return Created($"/api/campaigns/{result.Id}", result);
    }

    /// <summary>
    /// POST /api/campaigns/{id}/external-mapping — admin sets ExternalCampaignId and Source
    /// </summary>
    [HttpPost("{id:guid}/external-mapping")]
    public async Task<IActionResult> SetExternalMapping(Guid id, [FromBody] SetExternalMappingBody body)
    {
        var campaign = await _campaignRepository.GetByIdAsync(id);
        if (campaign == null) throw new NotFoundException("Campaign", id);

        campaign.ExternalCampaignId = body.ExternalCampaignId;
        campaign.UpdatedAt = DateTime.UtcNow;
        await _campaignRepository.UpdateAsync(campaign);

        return Ok(new { campaign.Id, campaign.ExternalCampaignId });
    }
}

public record SetExternalMappingBody(string ExternalCampaignId);