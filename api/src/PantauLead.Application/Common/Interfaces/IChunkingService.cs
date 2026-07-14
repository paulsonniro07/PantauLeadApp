using PantauLead.Domain.Entities;

namespace PantauLead.Application.Common.Interfaces;

/// <summary>
/// Splits a LeadNote's content into document chunks suitable for embedding.
/// One chunk per interaction (WhatsApp message, call log entry, note).
/// If a single note exceeds ~500 tokens, splits with overlap.
/// </summary>
public interface IChunkingService
{
    /// <summary>
    /// Chunk a LeadNote into one or more LeadDocumentChunks.
    /// </summary>
    List<LeadDocumentChunk> Chunk(LeadNote note, Lead lead);
}