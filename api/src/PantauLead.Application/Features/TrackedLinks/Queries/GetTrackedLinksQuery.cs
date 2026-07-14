using MediatR;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Features.TrackedLinks.Dtos;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.TrackedLinks.Queries;

public record GetTrackedLinksQuery(Guid? SalesRepId) : IRequest<List<TrackedLinkDto>>;

public class GetTrackedLinksHandler : IRequestHandler<GetTrackedLinksQuery, List<TrackedLinkDto>>
{
    private readonly IGenericRepository<TrackedLink> _repository;

    public GetTrackedLinksHandler(IGenericRepository<TrackedLink> repository) => _repository = repository;

    public async Task<List<TrackedLinkDto>> Handle(GetTrackedLinksQuery request, CancellationToken ct)
    {
        var query = _repository.Query()
            .Include(t => t.Campaign)
                .ThenInclude(c => c.Source)
            .Where(t => !t.IsDeleted);

        if (request.SalesRepId.HasValue)
            query = query.Where(t => t.SalesRepId == request.SalesRepId.Value);

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return items.Select(t => new TrackedLinkDto
        {
            Id = t.Id,
            CampaignId = t.CampaignId,
            CampaignName = t.Campaign.Name,
            SalesRepId = t.SalesRepId,
            Slug = t.Slug,
            ShareableUrl = $"/r/{t.Slug}",
            CreatedAt = t.CreatedAt
        }).ToList();
    }
}