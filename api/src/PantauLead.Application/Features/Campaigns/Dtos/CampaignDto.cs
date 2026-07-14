namespace PantauLead.Application.Features.Campaigns.Dtos;

public class CampaignDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string UtmCampaignTag { get; set; } = string.Empty;
    public string? ExternalCampaignId { get; set; }
}

public class CreateCampaignDto
{
    public string Name { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public string UtmCampaignTag { get; set; } = string.Empty;
}