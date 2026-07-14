using PantauLead.Domain.Enums;

namespace PantauLead.Application.Common.Interfaces;

/// <summary>
/// Orchestrates the RAG retrieval + generation flow.
/// Kept as a separate service (not a MediatR handler directly) so retrieval, 
/// generation, and filtering remain independently testable and swappable.
/// </summary>
public interface IRagQueryService
{
    /// <summary>
    /// Answer a natural-language question grounded in lead data.
    /// </summary>
    Task<RagAnswer> AskAsync(RagQuery query, CancellationToken ct = default);
}

public class RagQuery
{
    public string Question { get; set; } = string.Empty;
    public string? LanguageHint { get; set; } // "id" or "en"
    public RagQueryFilters? Filters { get; set; }
}

public class RagQueryFilters
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? CampaignSource { get; set; }
    public string? PipelineStage { get; set; }
    public Guid? LeadId { get; set; }
}

public class RagAnswer
{
    public string Answer { get; set; } = string.Empty;
    public List<string> SourceLeadIds { get; set; } = new();
    public bool InsufficientContext { get; set; }
    public string? DetectedLanguage { get; set; }
    public int TokensUsed { get; set; }
}