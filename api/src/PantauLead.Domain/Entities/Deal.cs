using PantauLead.Domain.Common;
using PantauLead.Domain.Enums;

namespace PantauLead.Domain.Entities;

public class Deal : BaseEntity
{
    public Guid LeadId { get; set; }
    public decimal SalePrice { get; set; }
    public decimal Margin { get; set; }
    public DateTime ClosedAt { get; set; } = DateTime.UtcNow;
    public DealStatus Status { get; set; } = DealStatus.Active;

    // Navigation properties
    public Lead Lead { get; set; } = null!;
}