using PantauLead.Domain.Common;
using PantauLead.Domain.Enums;

namespace PantauLead.Domain.Entities;

/// <summary>
/// A chunk of text from a LeadNote, embedded as a vector for semantic search.
/// One LeadNote can produce multiple chunks if the note exceeds ~500 tokens.
/// The Embedding is stored as a float array; EF Core + pgvector handles the 
/// conversion to/from a PostgreSQL vector column (configured in Infrastructure).
/// </summary>
public class LeadDocumentChunk : BaseEntity
{
    public Guid LeadId { get; set; }
    public Guid? LeadNoteId { get; set; }
    public NoteSourceType SourceType { get; set; } = NoteSourceType.Note;
    public string Content { get; set; } = string.Empty;
    public NoteLanguage Language { get; set; } = NoteLanguage.Id;

    /// <summary>
    /// Embedding vector (dimension 1024 for bge-m3). 
    /// Stored as PostgreSQL vector(1024) column via EF value converter.
    /// </summary>
    public float[]? Embedding { get; set; }

    public int ChunkIndex { get; set; }
    public string? LeadStageAtTime { get; set; } // snapshot of Lead.Stage when chunked
    public string? CarInterestAtTime { get; set; } // snapshot of Lead.CarInterest when chunked

    // Keep track of whether content changed since last embedding
    public string? ContentHash { get; set; }
    public DateTime? LastEmbeddedAt { get; set; }

    // Navigation
    public Lead Lead { get; set; } = null!;
    public LeadNote? LeadNote { get; set; }
}
