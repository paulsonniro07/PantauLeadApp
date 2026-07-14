using PantauLead.Domain.Common;

namespace PantauLead.Domain.Entities;

public class Campaign : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public string UtmCampaignTag { get; set; } = string.Empty;
    public string? ExternalCampaignId { get; set; }

    // Navigation properties
    public Source Source { get; set; } = null!;
    public ICollection<TrackedLink> TrackedLinks { get; set; } = new List<TrackedLink>();
}