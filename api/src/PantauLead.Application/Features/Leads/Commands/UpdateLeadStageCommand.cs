using MediatR;
using PantauLead.Application.Common.Exceptions;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Application.Features.Leads.Dtos;
using PantauLead.Domain.Entities;
using PantauLead.Domain.Enums;

namespace PantauLead.Application.Features.Leads.Commands;

public record UpdateLeadStageCommand(Guid Id, string Stage) : IRequest<LeadDto>;

public class UpdateLeadStageHandler : IRequestHandler<UpdateLeadStageCommand, LeadDto>
{
    private readonly IGenericRepository<Lead> _repository;

    public UpdateLeadStageHandler(IGenericRepository<Lead> repository) => _repository = repository;

    private static readonly Dictionary<LeadStage, LeadStage[]> ValidTransitions = new()
    {
        [LeadStage.New] = [LeadStage.Contacted, LeadStage.Lost],
        [LeadStage.Contacted] = [LeadStage.TestDrive, LeadStage.Lost],
        [LeadStage.TestDrive] = [LeadStage.Negotiation, LeadStage.Lost],
        [LeadStage.Negotiation] = [LeadStage.Won, LeadStage.Lost],
    };

    public async Task<LeadDto> Handle(UpdateLeadStageCommand request, CancellationToken ct)
    {
        var lead = await _repository.GetByIdAsync(request.Id, ct);
        if (lead == null)
            throw new NotFoundException("Lead", request.Id);

        if (!Enum.TryParse<LeadStage>(request.Stage, true, out var newStage))
            throw new AppValidationException($"Invalid stage: {request.Stage}");

        if (!ValidTransitions.TryGetValue(lead.Stage, out var allowed) || !allowed.Contains(newStage))
            throw new AppValidationException($"Cannot transition from {lead.Stage} to {newStage}");

        lead.Stage = newStage;
        lead = await _repository.UpdateAsync(lead, ct);

        return new LeadDto
        {
            Id = lead.Id, Name = lead.Name, Phone = lead.Phone,
            CarInterest = lead.CarInterest, FirstTouchClickId = lead.FirstTouchClickId,
            LastTouchClickId = lead.LastTouchClickId, Stage = lead.Stage.ToString(),
            CreatedAt = lead.CreatedAt
        };
    }
}