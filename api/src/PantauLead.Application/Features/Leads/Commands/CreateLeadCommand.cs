using MediatR;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Features.Leads.Dtos;
using PantauLead.Domain.Entities;
using PantauLead.Domain.Enums;

namespace PantauLead.Application.Features.Leads.Commands;

public record CreateLeadCommand(
    string Name, string Phone, string? CarInterest,
    Guid? TrackedLinkId, string? UtmSource, string? UtmCampaign)
    : IRequest<LeadDto>;

public class CreateLeadHandler : IRequestHandler<CreateLeadCommand, LeadDto>
{
    private readonly IGenericRepository<Lead> _leadRepository;
    private readonly IGenericRepository<Click> _clickRepository;
    private readonly IGenericRepository<TrackedLink> _linkRepository;

    public CreateLeadHandler(
        IGenericRepository<Lead> leadRepository,
        IGenericRepository<Click> clickRepository,
        IGenericRepository<TrackedLink> linkRepository)
    {
        _leadRepository = leadRepository;
        _clickRepository = clickRepository;
        _linkRepository = linkRepository;
    }

    public async Task<LeadDto> Handle(CreateLeadCommand request, CancellationToken ct)
    {
        // Determine the Click to link
        Guid? firstTouchClickId = null;

        if (request.TrackedLinkId.HasValue)
        {
            // Find the most recent Click for this TrackedLink
            var click = await _clickRepository.Query()
                .Where(c => c.TrackedLinkId == request.TrackedLinkId.Value && !c.IsDeleted)
                .OrderByDescending(c => c.Timestamp)
                .FirstOrDefaultAsync(ct);

            if (click != null)
                firstTouchClickId = click.Id;
        }
        else if (!string.IsNullOrEmpty(request.UtmSource) && !string.IsNullOrEmpty(request.UtmCampaign))
        {
            // Try to match by UTM params — find a Click where the tracked link's campaign matches
            var click = await _clickRepository.Query()
                .Include(c => c.TrackedLink)
                    .ThenInclude(t => t.Campaign)
                        .ThenInclude(ca => ca.Source)
                .Where(c => c.TrackedLink.Campaign.UtmCampaignTag == request.UtmCampaign
                    && c.TrackedLink.Campaign.Source.Name == request.UtmSource
                    && !c.IsDeleted)
                .OrderByDescending(c => c.Timestamp)
                .FirstOrDefaultAsync(ct);

            if (click != null)
                firstTouchClickId = click.Id;
        }

        // Check for existing lead with same phone (not Won/Lost)
        var existingLead = await _leadRepository.Query()
            .FirstOrDefaultAsync(l => l.Phone == request.Phone
                && l.Stage != LeadStage.Won
                && l.Stage != LeadStage.Lost
                && !l.IsDeleted, ct);

        if (existingLead != null)
        {
            // Update last touch
            if (firstTouchClickId.HasValue)
            {
                existingLead.LastTouchClickId = firstTouchClickId.Value;
                await _leadRepository.UpdateAsync(existingLead, ct);
            }

            return MapToDto(existingLead);
        }

        // Create new lead
        var lead = new Lead
        {
            Name = request.Name,
            Phone = request.Phone,
            CarInterest = request.CarInterest,
            FirstTouchClickId = firstTouchClickId,
            Stage = LeadStage.New
        };

        lead = await _leadRepository.CreateAsync(lead, ct);
        return MapToDto(lead);
    }

    private static LeadDto MapToDto(Lead l) => new()
    {
        Id = l.Id,
        Name = l.Name,
        Phone = l.Phone,
        CarInterest = l.CarInterest,
        FirstTouchClickId = l.FirstTouchClickId,
        LastTouchClickId = l.LastTouchClickId,
        Stage = l.Stage.ToString(),
        CreatedAt = l.CreatedAt
    };
}