using System.Security.Cryptography;
using System.Text;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;

namespace PantauLead.Infrastructure.Rag;

/// <summary>
/// Chunks LeadNote content into document chunks.
/// Strategy: per-interaction (one LeadNote = at least one chunk).
/// If a note exceeds ~500 tokens (~2000 chars), splits at paragraph boundaries with ~50 token overlap.
/// </summary>
public class ChunkingService : IChunkingService
{
    private const int MaxChunkChars = 2000; // roughly 500 tokens for bilingual text
    private const int OverlapChars = 200;   // roughly 50 tokens overlap

    public List<LeadDocumentChunk> Chunk(LeadNote note, Lead lead)
    {
        var chunks = new List<LeadDocumentChunk>();
        var content = note.Content;
        var stageAtTime = lead.Stage.ToString();
        var carInterestAtTime = lead.CarInterest;

        if (string.IsNullOrEmpty(content))
            return chunks;

        if (content.Length <= MaxChunkChars)
        {
            // Single chunk for short content
            chunks.Add(CreateChunk(note, lead.Id, content, stageAtTime, carInterestAtTime, 0));
            return chunks;
        }

        // Split long content into paragraphs, then combine up to MaxChunkChars
        var paragraphs = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var currentBuilder = new StringBuilder();
        var currentIndex = 0;

        foreach (var paragraph in paragraphs)
        {
            if (currentBuilder.Length + paragraph.Length > MaxChunkChars && currentBuilder.Length > 0)
            {
                chunks.Add(CreateChunk(note, lead.Id, currentBuilder.ToString().Trim(), stageAtTime, carInterestAtTime, currentIndex++));
                // Keep last OverlapChars for overlap
                var overlapText = currentBuilder.Length > OverlapChars
                    ? currentBuilder.ToString()[^OverlapChars..]
                    : currentBuilder.ToString();
                currentBuilder.Clear();
                currentBuilder.Append(overlapText);
                currentBuilder.Append('\n');
            }
            currentBuilder.Append(paragraph);
            currentBuilder.Append('\n');
        }

        if (currentBuilder.Length > 0)
        {
            chunks.Add(CreateChunk(note, lead.Id, currentBuilder.ToString().Trim(), stageAtTime, carInterestAtTime, currentIndex));
        }

        return chunks;
    }

    private static LeadDocumentChunk CreateChunk(LeadNote note, Guid leadId, string content,
        string stageAtTime, string? carInterestAtTime, int chunkIndex)
    {
        return new LeadDocumentChunk
        {
            LeadId = leadId,
            LeadNoteId = note.Id,
            SourceType = note.SourceType,
            Content = content,
            Language = note.Language,
            ChunkIndex = chunkIndex,
            LeadStageAtTime = stageAtTime,
            CarInterestAtTime = carInterestAtTime,
            // Content hash is set after embedding is generated
            ContentHash = ComputeHash(content),
            LastEmbeddedAt = null
        };
    }

    public static string ComputeHash(string content)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes)[..16]; // first 16 chars is sufficient for change detection
    }
}