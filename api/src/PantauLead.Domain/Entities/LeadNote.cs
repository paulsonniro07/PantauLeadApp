using PantauLead.Domain.Common;
using PantauLead.Domain.Enums;

namespace PantauLead.Domain.Entities;

/// <summary>
/// Stores a single note/interaction/WhatsApp message/call log entry for a Lead.
/// One LeadNote = one interaction. Chunked into LeadDocumentChunks for RAG.
/// </summary>
public class LeadNote : BaseEntity
{
    public Guid LeadId { get; set; }
    public NoteSourceType SourceType { get; set; } = NoteSourceType.Note;
    public Guid? SourceId { get; set; } // FK to original record (nullable for manual notes)
    public string Content { get; set; } = string.Empty;
    public NoteLanguage Language { get; set; } = NoteLanguage.Id;

    // Navigation
    public Lead Lead { get; set; } = null!;
    public ICollection<LeadDocumentChunk> Chunks { get; set; } = new List<LeadDocumentChunk>();
}