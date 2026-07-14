using MediatR;
using Microsoft.EntityFrameworkCore;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;
using PantauLead.Domain.Enums;

namespace PantauLead.Application.Features.Dashboard.Queries;

public record GetDashboardSummaryQuery(DateTime From, DateTime To) : IRequest<DashboardSummaryDto>;

public class DashboardSummaryDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<SourceBreakdown> Sources { get; set; } = [];
    public TotalsDto Totals { get; set; } = new();
}

public class SourceBreakdown
{
    public string SourceName { get; set; } = string.Empty;
    public int LeadCount { get; set; }
    public int DealCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalMargin { get; set; }
    public decimal TotalSpend { get; set; }
    public decimal CostPerLead => LeadCount > 0 ? TotalSpend / LeadCount : 0;
    public decimal CostPerSale => DealCount > 0 ? TotalSpend / DealCount : 0;
    public int FirstTouchCount { get; set; }
    public int LastTouchCount { get; set; }
    public List<CampaignBreakdown> Campaigns { get; set; } = [];
}

public class CampaignBreakdown
{
    public string CampaignName { get; set; } = string.Empty;
    public int LeadCount { get; set; }
    public int DealCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalMargin { get; set; }
    public decimal TotalSpend { get; set; }
    public decimal CostPerLead => LeadCount > 0 ? TotalSpend / LeadCount : 0;
    public decimal CostPerSale => DealCount > 0 ? TotalSpend / DealCount : 0;
    public int FirstTouchCount { get; set; }
    public int LastTouchCount { get; set; }
}

public class TotalsDto
{
    public int LeadCount { get; set; }
    public int DealCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalMargin { get; set; }
    public decimal TotalSpend { get; set; }
    public decimal CostPerLead => LeadCount > 0 ? TotalSpend / LeadCount : 0;
    public decimal CostPerSale => DealCount > 0 ? TotalSpend / DealCount : 0;
}

public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly IGenericRepository<Source> _sourceRepo;
    private readonly IGenericRepository<Campaign> _campaignRepo;
    private readonly IGenericRepository<Lead> _leadRepo;
    private readonly IGenericRepository<Deal> _dealRepo;
    private readonly IGenericRepository<AdSpendDaily> _spendRepo;
    public GetDashboardSummaryHandler(
        IGenericRepository<Source> sourceRepo,
        IGenericRepository<Campaign> campaignRepo,
        IGenericRepository<Lead> leadRepo,
        IGenericRepository<Deal> dealRepo,
        IGenericRepository<AdSpendDaily> spendRepo)
    {
        _sourceRepo = sourceRepo;
        _campaignRepo = campaignRepo;
        _leadRepo = leadRepo;
        _dealRepo = dealRepo;
        _spendRepo = spendRepo;
    }

    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery request, CancellationToken ct)
    {
        var sources = await _sourceRepo.Query().Where(s => !s.IsDeleted).ToListAsync(ct);
        var campaigns = await _campaignRepo.Query()
            .Include(c => c.Source)
            .Where(c => !c.IsDeleted)
            .ToListAsync(ct);
        var leads = await _leadRepo.Query()
            .Include(l => l.FirstTouchClick).ThenInclude(c => c!.TrackedLink).ThenInclude(t => t.Campaign)
            .Include(l => l.LastTouchClick).ThenInclude(c => c!.TrackedLink).ThenInclude(t => t.Campaign)
            .Where(l => l.CreatedAt >= request.From && l.CreatedAt <= request.To && !l.IsDeleted)
            .ToListAsync(ct);
        var deals = await _dealRepo.Query()
            .Include(d => d.Lead)
            .Where(d => d.ClosedAt >= request.From && d.ClosedAt <= request.To && d.Status == DealStatus.Active && !d.IsDeleted)
            .ToListAsync(ct);
        var spends = await _spendRepo.Query()
            .Include(s => s.Campaign)
            .Where(s => s.Date >= request.From && s.Date <= request.To && !s.IsDeleted)
            .ToListAsync(ct);

        var sourceBreakdowns = sources.Select(source =>
        {
            var sourceCampaigns = campaigns.Where(c => c.SourceId == source.Id).ToList();
            var campaignBreakdowns = sourceCampaigns.Select(c =>
            {
                var cLeads = leads.Where(l => l.FirstTouchClick?.TrackedLink?.CampaignId == c.Id).ToList();
                var cFirstTouch = cLeads.Count;
                var cLastTouch = leads.Count(l => l.LastTouchClick?.TrackedLink?.CampaignId == c.Id);
                var cDeals = deals.Where(d => cLeads.Any(l => l.Id == d.LeadId)).ToList();
                var cSpend = spends.Where(s => s.CampaignId == c.Id).Sum(s => s.Spend);

                return new CampaignBreakdown
                {
                    CampaignName = c.Name,
                    LeadCount = cLeads.Count,
                    DealCount = cDeals.Count,
                    TotalRevenue = cDeals.Sum(d => d.SalePrice),
                    TotalMargin = cDeals.Sum(d => d.Margin),
                    TotalSpend = cSpend,
                    FirstTouchCount = cFirstTouch,
                    LastTouchCount = cLastTouch
                };
            }).ToList();

            var sLeads = leads.Where(l =>
                sourceCampaigns.Any(c =>
                    l.FirstTouchClick?.TrackedLink?.CampaignId == c.Id)).ToList();
            var sDeals = deals.Where(d => sLeads.Any(l => l.Id == d.LeadId)).ToList();
            var sSpend = spends.Where(s => sourceCampaigns.Any(c => c.Id == s.CampaignId)).Sum(s => s.Spend);

            return new SourceBreakdown
            {
                SourceName = source.Name,
                LeadCount = sLeads.Count,
                DealCount = sDeals.Count,
                TotalRevenue = sDeals.Sum(d => d.SalePrice),
                TotalMargin = sDeals.Sum(d => d.Margin),
                TotalSpend = sSpend,
                FirstTouchCount = leads.Count(l =>
                    sourceCampaigns.Any(c => l.FirstTouchClick?.TrackedLink?.CampaignId == c.Id)),
                LastTouchCount = leads.Count(l =>
                    sourceCampaigns.Any(c => l.LastTouchClick?.TrackedLink?.CampaignId == c.Id)),
                Campaigns = campaignBreakdowns
            };
        }).ToList();

        return new DashboardSummaryDto
        {
            From = request.From,
            To = request.To,
            Sources = sourceBreakdowns,
            Totals = new TotalsDto
            {
                LeadCount = sourceBreakdowns.Sum(s => s.LeadCount),
                DealCount = sourceBreakdowns.Sum(s => s.DealCount),
                TotalRevenue = sourceBreakdowns.Sum(s => s.TotalRevenue),
                TotalMargin = sourceBreakdowns.Sum(s => s.TotalMargin),
                TotalSpend = sourceBreakdowns.Sum(s => s.TotalSpend)
            }
        };
    }
}