using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Exceptions;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;

namespace PantauLead.Application.Features.Tracking.Commands;

public record LogClickCommand(string Slug, string? IpAddress, string? UserAgent) : IRequest<LogClickResult>;

public record LogClickResult(Guid ClickId, string RedirectUrl);

public class LogClickHandler : IRequestHandler<LogClickCommand, LogClickResult>
{
    private readonly IGenericRepository<TrackedLink> _linkRepository;
    private readonly IGenericRepository<Click> _clickRepository;

    public LogClickHandler(
        IGenericRepository<TrackedLink> linkRepository,
        IGenericRepository<Click> clickRepository)
    {
        _linkRepository = linkRepository;
        _clickRepository = clickRepository;
    }

    public async Task<LogClickResult> Handle(LogClickCommand request, CancellationToken ct)
    {
        var trackedLink = await _linkRepository.Query()
            .Include(t => t.Campaign)
                .ThenInclude(c => c.Source)
            .FirstOrDefaultAsync(t => t.Slug == request.Slug && !t.IsDeleted, ct);

        if (trackedLink == null)
            throw new NotFoundException("TrackedLink", request.Slug);

        var ipHash = !string.IsNullOrEmpty(request.IpAddress)
            ? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.IpAddress)))
            : "unknown";

        var click = new Click
        {
            TrackedLinkId = trackedLink.Id,
            IpHash = ipHash,
            UserAgent = request.UserAgent,
            Timestamp = DateTime.UtcNow
        };

        await _clickRepository.CreateAsync(click, ct);

        // Build redirect URL with UTM params
        var utmSource = trackedLink.Campaign.Source.Name;
        var utmCampaign = trackedLink.Campaign.UtmCampaignTag;
        var redirectUrl = $"?utm_source={Uri.EscapeDataString(utmSource)}&utm_campaign={Uri.EscapeDataString(utmCampaign)}";

        return new LogClickResult(click.Id, redirectUrl);
    }
}