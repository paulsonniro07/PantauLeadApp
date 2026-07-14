using MediatR;
using PantauLead.Application.Common.Exceptions;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.TrackedLinks.Commands;

public record CreateTrackedLinkCommand(Guid CampaignId, Guid SalesRepId) : IRequest<CreateTrackedLinkResult>;

public record CreateTrackedLinkResult(Guid Id, string Slug);

public class CreateTrackedLinkHandler : IRequestHandler<CreateTrackedLinkCommand, CreateTrackedLinkResult>
{
    private readonly IGenericRepository<TrackedLink> _repository;
    private readonly IGenericRepository<Campaign> _campaignRepository;

    public CreateTrackedLinkHandler(
        IGenericRepository<TrackedLink> repository,
        IGenericRepository<Campaign> campaignRepository)
    {
        _repository = repository;
        _campaignRepository = campaignRepository;
    }

    public async Task<CreateTrackedLinkResult> Handle(CreateTrackedLinkCommand request, CancellationToken ct)
    {
        var campaign = await _campaignRepository.GetByIdAsync(request.CampaignId, ct);
        if (campaign == null)
            throw new NotFoundException("Campaign", request.CampaignId);

        var trackedLink = new TrackedLink
        {
            CampaignId = request.CampaignId,
            SalesRepId = request.SalesRepId,
            Slug = GenerateSlug()
        };

        trackedLink = await _repository.CreateAsync(trackedLink, ct);

        return new CreateTrackedLinkResult(trackedLink.Id, trackedLink.Slug);
    }

    private static string GenerateSlug()
    {
        const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
        var random = new Random();
        return new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
    }
}