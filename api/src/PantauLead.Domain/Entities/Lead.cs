using PantauLead.Domain.Common;
using PantauLead.Domain.Enums;

namespace PantauLead.Domain.Entities;

public class Lead : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? CarInterest { get; set; }
    public Guid? FirstTouchClickId { get; set; }
    public Guid? LastTouchClickId { get; set; }
    public LeadStage Stage { get; set; } = LeadStage.New;

    // Navigation properties
    public Click? FirstTouchClick { get; set; }
    public Click? LastTouchClick { get; set; }
    public Deal? Deal { get; set; }
}