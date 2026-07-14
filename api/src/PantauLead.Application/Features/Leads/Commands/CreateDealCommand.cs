using MediatR;
using PantauLead.Application.Common.Exceptions;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;
using PantauLead.Domain.Enums;

namespace PantauLead.Application.Features.Leads.Commands;

public record CreateDealCommand(Guid LeadId, decimal SalePrice, decimal Margin) : IRequest<Guid>;

public class CreateDealHandler : IRequestHandler<CreateDealCommand, Guid>
{
    private readonly IGenericRepository<Lead> _leadRepository;
    private readonly IGenericRepository<Deal> _dealRepository;

    public CreateDealHandler(
        IGenericRepository<Lead> leadRepository,
        IGenericRepository<Deal> dealRepository)
    {
        _leadRepository = leadRepository;
        _dealRepository = dealRepository;
    }

    public async Task<Guid> Handle(CreateDealCommand request, CancellationToken ct)
    {
        var lead = await _leadRepository.GetByIdAsync(request.LeadId, ct);
        if (lead == null) throw new NotFoundException("Lead", request.LeadId);
        if (lead.Stage != LeadStage.Won)
            throw new AppValidationException("Deal can only be created when Lead stage is Won");

        var deal = new Deal
        {
            LeadId = request.LeadId,
            SalePrice = request.SalePrice,
            Margin = request.Margin,
            ClosedAt = DateTime.UtcNow,
            Status = DealStatus.Active
        };

        deal = await _dealRepository.CreateAsync(deal, ct);
        return deal.Id;
    }
}