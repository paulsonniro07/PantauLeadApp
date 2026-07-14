namespace PantauLead.Application.Features.TrackedLinks.Dtos;

public class TrackedLinkDto
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public Guid SalesRepId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string ShareableUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateTrackedLinkResult
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string ShareableUrl { get; set; } = string.Empty;
}