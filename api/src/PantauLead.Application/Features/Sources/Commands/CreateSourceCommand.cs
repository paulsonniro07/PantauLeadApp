using MediatR;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Features.Sources.Dtos;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.Sources.Commands;

public record CreateSourceCommand(string Name) : IRequest<SourceDto>;

public class CreateSourceHandler : IRequestHandler<CreateSourceCommand, SourceDto>
{
    private readonly IGenericRepository<Source> _repository;

    public CreateSourceHandler(IGenericRepository<Source> repository) => _repository = repository;

    public async Task<SourceDto> Handle(CreateSourceCommand request, CancellationToken ct)
    {
        var source = new Source { Name = request.Name };
        source = await _repository.CreateAsync(source, ct);
        return new SourceDto { Id = source.Id, Name = source.Name };
    }
}