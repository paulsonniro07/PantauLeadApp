using MediatR;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Common.Models;
using PantauLead.Application.Features.Leads.Dtos;
using PantauLead.Domain.Common;
using PantauLead.Domain.Entities;
using PantauLead.Domain.Enums;

namespace PantauLead.Application.Features.Leads.Queries;

public record GetLeadsQuery(PaginationFilter Filter, string? Stage, string? Source) : IRequest<PaginatedList<LeadDto>>;

public class GetLeadsHandler : IRequestHandler<GetLeadsQuery, PaginatedList<LeadDto>>
{
    private readonly IGenericRepository<Lead> _repository;

    public GetLeadsHandler(IGenericRepository<Lead> repository) => _repository = repository;

    public async Task<PaginatedList<LeadDto>> Handle(GetLeadsQuery request, CancellationToken ct)
    {
        var query = _repository.Query();

        if (!string.IsNullOrEmpty(request.Stage) && Enum.TryParse<LeadStage>(request.Stage, true, out var stage))
            query = query.Where(l => l.Stage == stage);

        if (!string.IsNullOrEmpty(request.Source))
            query = query.Where(l => l.FirstTouchClick != null && l.FirstTouchClick.TrackedLink.Campaign.Source.Name == request.Source);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((request.Filter.PageNumber - 1) * request.Filter.PageSize)
            .Take(request.Filter.PageSize)
            .ToListAsync(ct);

        return new PaginatedList<LeadDto>(
            items.Select(l => new LeadDto
            {
                Id = l.Id, Name = l.Name, Phone = l.Phone,
                CarInterest = l.CarInterest, FirstTouchClickId = l.FirstTouchClickId,
                LastTouchClickId = l.LastTouchClickId, Stage = l.Stage.ToString(),
                CreatedAt = l.CreatedAt
            }).ToList(),
            totalCount, request.Filter.PageNumber, request.Filter.PageSize);
    }
}