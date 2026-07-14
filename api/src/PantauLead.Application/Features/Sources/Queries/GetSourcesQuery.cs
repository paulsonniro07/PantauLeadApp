using MediatR;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Common.Models;
using PantauLead.Application.Features.Sources.Dtos;
using PantauLead.Domain.Common;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.Sources.Queries;

public record GetSourcesQuery(PaginationFilter Filter) : IRequest<PaginatedList<SourceDto>>;

public class GetSourcesHandler : IRequestHandler<GetSourcesQuery, PaginatedList<SourceDto>>
{
    private readonly IGenericRepository<Source> _repository;

    public GetSourcesHandler(IGenericRepository<Source> repository) => _repository = repository;

    public async Task<PaginatedList<SourceDto>> Handle(GetSourcesQuery request, CancellationToken ct)
    {
        var result = await _repository.GetPagedAsync(request.Filter);
        return new PaginatedList<SourceDto>(
            result.Data.Select(s => new SourceDto { Id = s.Id, Name = s.Name }).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize);
    }
}