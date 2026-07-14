using MediatR;
using PantauLead.Application.Common.Exceptions;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Features.Campaigns.Dtos;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.Campaigns.Commands;

public record CreateCampaignCommand(string Name, Guid SourceId, string UtmCampaignTag) : IRequest<CampaignDto>;

public class CreateCampaignHandler : IRequestHandler<CreateCampaignCommand, CampaignDto>
{
    private readonly IGenericRepository<Campaign> _repository;
    private readonly IGenericRepository<Source> _sourceRepository;

    public CreateCampaignHandler(IGenericRepository<Campaign> repository, IGenericRepository<Source> sourceRepository)
    {
        _repository = repository;
        _sourceRepository = sourceRepository;
    }

    public async Task<CampaignDto> Handle(CreateCampaignCommand request, CancellationToken ct)
    {
        var source = await _sourceRepository.GetByIdAsync(request.SourceId, ct);
        if (source == null)
            throw new NotFoundException("Source", request.SourceId);

        var campaign = new Campaign
        {
            Name = request.Name,
            SourceId = request.SourceId,
            UtmCampaignTag = request.UtmCampaignTag
        };
        campaign = await _repository.CreateAsync(campaign, ct);

        return new CampaignDto
        {
            Id = campaign.Id,
            Name = campaign.Name,
            SourceId = campaign.SourceId,
            SourceName = source.Name,
            UtmCampaignTag = campaign.UtmCampaignTag
        };
    }
}