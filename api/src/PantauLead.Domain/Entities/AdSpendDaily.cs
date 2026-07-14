using PantauLead.Domain.Common;

namespace PantauLead.Domain.Entities;

public class AdSpendDaily : BaseEntity
{
    public Guid CampaignId { get; set; }
    public DateTime Date { get; set; }
    public decimal Spend { get; set; }
    public int Impressions { get; set; }
    public int Clicks { get; set; }
    public string Source { get; set; } = string.Empty;

    // Navigation properties
    public Campaign Campaign { get; set; } = null!;
}