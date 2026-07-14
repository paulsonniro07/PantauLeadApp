using MediatR;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Common.Models;
using PantauLead.Application.Features.Campaigns.Dtos;
using PantauLead.Domain.Common;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.Campaigns.Queries;

public record GetCampaignsQuery(PaginationFilter Filter) : IRequest<PaginatedList<CampaignDto>>;

public class GetCampaignsHandler : IRequestHandler<GetCampaignsQuery, PaginatedList<CampaignDto>>
{
    private readonly IGenericRepository<Campaign> _repository;

    public GetCampaignsHandler(IGenericRepository<Campaign> repository) => _repository = repository;

    public async Task<PaginatedList<CampaignDto>> Handle(GetCampaignsQuery request, CancellationToken ct)
    {
        var query = _repository.Query()
            .Include(c => c.Source)
            .Where(c => !c.IsDeleted);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((request.Filter.PageNumber - 1) * request.Filter.PageSize)
            .Take(request.Filter.PageSize)
            .ToListAsync(ct);

        return new PaginatedList<CampaignDto>(
            items.Select(c => new CampaignDto
            {
                Id = c.Id,
                Name = c.Name,
                SourceId = c.SourceId,
                SourceName = c.Source.Name,
                UtmCampaignTag = c.UtmCampaignTag,
                ExternalCampaignId = c.ExternalCampaignId
            }).ToList(),
            totalCount,
            request.Filter.PageNumber,
            request.Filter.PageSize);
    }
}