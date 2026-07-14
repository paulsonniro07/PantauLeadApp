using PantauLead.Domain.Common;

namespace PantauLead.Domain.Entities;

public class TrackedLink : BaseEntity
{
    public Guid CampaignId { get; set; }
    public Guid SalesRepId { get; set; }
    public string Slug { get; set; } = string.Empty;

    // Navigation properties
    public Campaign Campaign { get; set; } = null!;
    public ICollection<Click> Clicks { get; set; } = new List<Click>();
}