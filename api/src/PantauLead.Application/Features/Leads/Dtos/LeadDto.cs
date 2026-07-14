using PantauLead.Domain.Enums;

namespace PantauLead.Application.Features.Leads.Dtos;

public class LeadDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? CarInterest { get; set; }
    public Guid? FirstTouchClickId { get; set; }
    public Guid? LastTouchClickId { get; set; }
    public string Stage { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateLeadDto
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? CarInterest { get; set; }
    public Guid? TrackedLinkId { get; set; }
    public string? UtmSource { get; set; }
    public string? UtmCampaign { get; set; }
}

public class UpdateStageDto
{
    public string Stage { get; set; } = string.Empty;
}

public class CreateDealDto
{
    public decimal SalePrice { get; set; }
    public decimal Margin { get; set; }
}