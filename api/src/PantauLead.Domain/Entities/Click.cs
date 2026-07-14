using PantauLead.Domain.Common;

namespace PantauLead.Domain.Entities;

public class Click : BaseEntity
{
    public Guid TrackedLinkId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string IpHash { get; set; } = string.Empty;
    public string? UserAgent { get; set; }

    // Navigation properties
    public TrackedLink TrackedLink { get; set; } = null!;
}