using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Domain.Entities;
using PantauLead.Infrastructure.Persistence;

namespace PantauLead.Infrastructure.Rag;

/// <summary>
/// Orchestrates RAG retrieval + generation.
/// 
/// FLOW:
/// 1. Embed question → vector search (cosine distance, K=8)
/// 2. If question implies aggregation → run direct SQL (NOT LLM)
/// 3. Assemble prompt with context + structured data → call DeepSeek
/// 4. Parse response, return RagAnswer with cited lead IDs
/// 
/// This is a plain C# orchestration — no agent framework.
/// Structured so retrieval, generation, and filtering are separable for testing.
/// </summary>
public class RagQueryService : IRagQueryService
{
    private readonly AppDbContext _dbContext;
    private readonly IEmbeddingService _embeddingService;
    private readonly IDeepSeekService _deepSeekService;
    private readonly ILogger<RagQueryService> _logger;
    private readonly int _topK;

    public RagQueryService(
        AppDbContext dbContext,
        IEmbeddingService embeddingService,
        IDeepSeekService deepSeekService,
        ILogger<RagQueryService> logger,
        int topK = 8)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _deepSeekService = deepSeekService;
        _logger = logger;
        _topK = topK;
    }

    public async Task<RagAnswer> AskAsync(RagQuery query, CancellationToken ct = default)
    {
        // Step 1: Embed the question (non-fatal if embedding service is unreachable)
        float[]? queryEmbedding = null;
        try
        {
            queryEmbedding = await _embeddingService.EmbedAsync(query.Question, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Embedding service unavailable, falling back to keyword search");
        }

        // Step 2: Vector similarity search with optional metadata filters
        // Fall back to keyword search if no embeddings are available
        List<ChunkWithDistance> chunks;
        if (queryEmbedding != null)
        {
            chunks = await RetrieveChunksByVectorAsync(queryEmbedding, query, ct);
        }
        else
        {
            chunks = await RetrieveChunksByKeywordAsync(query, ct);
        }

        // If vector search returned nothing, try keyword search as fallback
        if (chunks.Count == 0 && queryEmbedding != null)
        {
            _logger.LogInformation("Vector search returned no results, falling back to keyword search");
            chunks = await RetrieveChunksByKeywordAsync(query, ct);
        }

        // Step 3: Check if question implies aggregation — route to direct SQL (NOT LLM)
        // Aggregation keywords detected here ensure exact numbers never go through the LLM.
        var structuredData = await TryGetStructuredDataAsync(query, chunks, ct);

        // Step 4: Check for insufficient context
        var insufficientContext = chunks.Count == 0;
        if (chunks.Count > 0 && chunks[0].Distance > 0.7f)
        {
            // Very high cosine distance = poor semantic match
            _logger.LogWarning("Best chunk distance {Dist} exceeds threshold — likely insufficient context", chunks[0].Distance);
            insufficientContext = true;
        }

        if (insufficientContext)
        {
            _logger.LogInformation("Insufficient context for question: {Question}", query.Question);
            return new RagAnswer
            {
                Answer = "Saya tidak dapat menemukan informasi yang relevan untuk menjawab pertanyaan ini berdasarkan data yang tersedia.",
                InsufficientContext = true,
                DetectedLanguage = DetectLanguage(query.Question)
            };
        }

        // Step 5: Assemble the prompt
        var (systemPrompt, userPrompt) = BuildPrompt(query.Question, chunks, structuredData);

        // Step 6: Call DeepSeek for generation
        var deepSeekRequest = new DeepSeekRequest
        {
            SystemPrompt = systemPrompt,
            UserPrompt = userPrompt,
            EstimatedInputTokens = EstimateTokens(systemPrompt + userPrompt),
            Temperature = 0.1 // low temperature for grounded answers
        };

        // Log the assembled prompt at Debug level for eval/debugging
        _logger.LogDebug("RAG prompt:\n---SYSTEM---\n{Sys}\n---USER---\n{User}", systemPrompt, userPrompt);

        var result = await _deepSeekService.GenerateAsync(deepSeekRequest, ct);

        if (!result.Success)
        {
            return new RagAnswer
            {
                Answer = $"Failed to generate answer: {result.ErrorMessage}",
                InsufficientContext = true,
                TokensUsed = result.InputTokens + result.OutputTokens
            };
        }

        // Step 7: Extract cited lead IDs from the answer
        var citedLeadIds = ExtractLeadIds(result.Content, chunks);

        return new RagAnswer
        {
            Answer = result.Content,
            SourceLeadIds = citedLeadIds,
            InsufficientContext = false,
            DetectedLanguage = DetectLanguage(query.Question),
            TokensUsed = result.InputTokens + result.OutputTokens
        };
    }

    private async Task<List<ChunkWithDistance>> RetrieveChunksByVectorAsync(
        float[] queryEmbedding, RagQuery query, CancellationToken ct)
    {
        // Build base query with optional filters
        var queryBase = _dbContext.Set<LeadDocumentChunk>()
            .Where(c => !c.IsDeleted && c.Embedding != null);

        // Apply metadata filters BEFORE the vector search (hybrid retrieval)
        if (query.Filters != null)
        {
            if (query.Filters.LeadId.HasValue)
                queryBase = queryBase.Where(c => c.LeadId == query.Filters.LeadId.Value);

            if (!string.IsNullOrEmpty(query.Filters.PipelineStage))
                queryBase = queryBase.Where(c => c.LeadStageAtTime == query.Filters.PipelineStage);

            if (!string.IsNullOrEmpty(query.Filters.CampaignSource))
                queryBase = queryBase.Where(c =>
                    c.Lead.FirstTouchClick != null &&
                    c.Lead.FirstTouchClick.TrackedLink.Campaign.Source.Name == query.Filters.CampaignSource);

            if (query.Filters.DateFrom.HasValue)
                queryBase = queryBase.Where(c => c.CreatedAt >= query.Filters.DateFrom.Value);

            if (query.Filters.DateTo.HasValue)
                queryBase = queryBase.Where(c => c.CreatedAt <= query.Filters.DateTo.Value);
        }

        // Load into memory for vector distance computation
        // NOTE: For large datasets, use pgvector's <#> operator via raw SQL.
        // For v1 (<1000 chunks), in-memory cosine distance is acceptable.
        var candidates = await queryBase
            .Include(c => c.Lead)
            .Select(c => new { c.Id, c.Content, c.Embedding, c.LeadId, c.SourceType, c.LeadStageAtTime, c.CarInterestAtTime, c.Language })
            .ToListAsync(ct);

        // Compute cosine distance
        var results = candidates
            .Where(c => c.Embedding != null && c.Embedding.Length == queryEmbedding.Length)
            .Select(c => new ChunkWithDistance
            {
                Id = c.Id,
                Content = c.Content,
                LeadId = c.LeadId,
                SourceType = c.SourceType.ToString(),
                LeadStageAtTime = c.LeadStageAtTime,
                CarInterestAtTime = c.CarInterestAtTime,
                Language = c.Language.ToString(),
                Distance = CosineDistance(c.Embedding!, queryEmbedding)
            })
            .OrderBy(c => c.Distance)
            .Take(_topK)
            .ToList();

        return results;
    }

    /// <summary>
    /// Fallback keyword search when embeddings are not available.
    /// Searches chunk Content using SQL LIKE and returns top-K results.
    /// </summary>
    private async Task<List<ChunkWithDistance>> RetrieveChunksByKeywordAsync(RagQuery query, CancellationToken ct)
    {
        var keywords = query.Question.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 2)
            .Select(w => w.ToLower())
            .ToList();

        if (keywords.Count == 0)
            return new List<ChunkWithDistance>();

        IQueryable<LeadDocumentChunk> queryBase = _dbContext.Set<LeadDocumentChunk>()
            .Where(c => !c.IsDeleted)
            .Include(c => c.Lead);

        // Apply metadata filters
        if (query.Filters != null)
        {
            if (query.Filters.LeadId.HasValue)
                queryBase = queryBase.Where(c => c.LeadId == query.Filters.LeadId.Value);

            if (!string.IsNullOrEmpty(query.Filters.PipelineStage))
                queryBase = queryBase.Where(c => c.LeadStageAtTime == query.Filters.PipelineStage);

            if (query.Filters.DateFrom.HasValue)
                queryBase = queryBase.Where(c => c.CreatedAt >= query.Filters.DateFrom.Value);

            if (query.Filters.DateTo.HasValue)
                queryBase = queryBase.Where(c => c.CreatedAt <= query.Filters.DateTo.Value);
        }

        var all = await queryBase.ToListAsync(ct);

        // Score each chunk by number of keyword matches
        var scored = all
            .Select(c => new
            {
                Chunk = c,
                Score = keywords.Count(k => c.Content.ToLower().Contains(k))
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(_topK)
            .Select((x, i) => new ChunkWithDistance
            {
                Id = x.Chunk.Id,
                Content = x.Chunk.Content,
                LeadId = x.Chunk.LeadId,
                SourceType = x.Chunk.SourceType.ToString(),
                LeadStageAtTime = x.Chunk.LeadStageAtTime,
                CarInterestAtTime = x.Chunk.CarInterestAtTime,
                Language = x.Chunk.Language.ToString(),
                Distance = 0f // keyword search doesn't produce distance
            })
            .ToList();

        _logger.LogInformation("Keyword search found {Count} results for {Q}", scored.Count, query.Question);
        return scored;
    }

    /// <summary>
    /// If the question implies an aggregation (count/sum/total/berapa), run a direct
    /// EF Core query against Deal/Lead tables. NEVER route aggregation through the LLM.
    /// </summary>
    private async Task<string?> TryGetStructuredDataAsync(RagQuery query, List<ChunkWithDistance> chunks, CancellationToken ct)
    {
        var questionLower = query.Question.ToLowerInvariant();

        // Heuristic: check for aggregation keywords
        // If the question is about counts or totals, we use SQL, not the LLM.
        var isAggregation = Regex.IsMatch(questionLower,
            @"\b(total|count|sum|average|rata[-\s]?rata|jumlah|berapa\s+banyak|how\s+many|total\s+revenue)\b");

        if (!isAggregation) return null;

        // Determine context from the question: which lead(s) or campaign?
        Guid? targetLeadId = query.Filters?.LeadId;
        if (!targetLeadId.HasValue && chunks.Count > 0)
            targetLeadId = chunks[0].LeadId;

        // Example: if asking about total revenue for a specific lead
        if (targetLeadId.HasValue)
        {
            var leadInfo = await _dbContext.Set<Lead>()
                .Where(l => l.Id == targetLeadId.Value && !l.IsDeleted)
                .Select(l => new
                {
                    l.Name,
                    l.Phone,
                    l.CarInterest,
                    l.Stage,
                    DealSalePrice = l.Deal!.SalePrice,
                    DealMargin = l.Deal!.Margin
                })
                .FirstOrDefaultAsync(ct);

            if (leadInfo != null)
            {
                return $"Lead: {leadInfo.Name} | Phone: {leadInfo.Phone} | Car Interest: {leadInfo.CarInterest} | " +
                       $"Stage: {leadInfo.Stage} | Deal Sale Price: {leadInfo.DealSalePrice:N0} | Deal Margin: {leadInfo.DealMargin:N0}";
            }
        }

        // If no specific lead, return totals (limited to seed data scope)
        var totalLeads = await _dbContext.Set<Lead>().CountAsync(l => !l.IsDeleted, ct);
        var totalDeals = await _dbContext.Set<Deal>().CountAsync(d => !d.IsDeleted && d.Status == Domain.Enums.DealStatus.Active, ct);
        var totalRevenue = await _dbContext.Set<Deal>()
            .Where(d => !d.IsDeleted && d.Status == Domain.Enums.DealStatus.Active)
            .SumAsync(d => (decimal?)d.SalePrice) ?? 0;

        return $"Total Leads: {totalLeads} | Total Deals (Won): {totalDeals} | Total Revenue: {totalRevenue:N0}";
    }

    private static (string systemPrompt, string userPrompt) BuildPrompt(
        string question, List<ChunkWithDistance> chunks, string? structuredData)
    {
        var contextBuilder = new StringBuilder();

        foreach (var chunk in chunks)
        {
            contextBuilder.AppendLine($"--- [Lead #{chunk.LeadId}] [{chunk.SourceType}] [{chunk.Language}] ---");
            contextBuilder.AppendLine($"Stage at time: {chunk.LeadStageAtTime ?? "N/A"} | Car Interest: {chunk.CarInterestAtTime ?? "N/A"}");
            contextBuilder.AppendLine(chunk.Content);
            contextBuilder.AppendLine();
        }

        var systemPrompt = @"You are a sales assistant for a car dealership CRM (PantauLead). Answer ONLY using the provided context below. If the context does not contain enough information to answer confidently, say so explicitly in the same language as the question — do not guess or fabricate numbers, dates, or names.

Respond in the same language the question was asked in (Bahasa Indonesia or English). Always cite the Lead ID(s) your answer is based on, in the format [Lead #1234].";

        var userBuilder = new StringBuilder();
        userBuilder.AppendLine("Context (from lead notes and interactions):");
        userBuilder.AppendLine(contextBuilder.ToString());

        if (!string.IsNullOrEmpty(structuredData))
        {
            userBuilder.AppendLine("Structured Data (from database — use these exact numbers, do not recalculate):");
            userBuilder.AppendLine(structuredData);
        }

        userBuilder.AppendLine();
        userBuilder.AppendLine($"Question: {question}");

        return (systemPrompt, userBuilder.ToString());
    }

    private static List<string> ExtractLeadIds(string answer, List<ChunkWithDistance> chunks)
    {
        var match = Regex.Matches(answer, @"\[Lead #([a-f0-9\-]+)\]", RegexOptions.IgnoreCase);
        if (match.Count > 0)
            return match.Select(m => m.Groups[1].Value).Distinct().ToList();

        // Fallback: use the top-K lead IDs from retrieval
        return chunks.Select(c => c.LeadId.ToString()).Distinct().Take(3).ToList();
    }

    private static float CosineDistance(float[] a, float[] b)
    {
        double dotProduct = 0, normA = 0, normB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        var similarity = dotProduct / (Math.Sqrt(normA) * Math.Sqrt(normB) + 1e-10);
        return (float)(1.0 - similarity);
    }

    private static int EstimateTokens(string text)
    {
        // Rough estimate: ~4 chars per token for mixed bilingual text
        return text.Length / 4;
    }

    private static string DetectLanguage(string text)
    {
        // Simple heuristic: check for common Indonesian words
        var idIndicators = new[] { "yang", "di ", "dan ", "dengan ", "tidak ", "apa ", "siapa", "berapa", "bagaimana" };
        if (idIndicators.Any(i => text.ToLower().Contains(i)))
            return "id";
        return "en";
    }
}

public class ChunkWithDistance
{
    public Guid Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public Guid LeadId { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public string? LeadStageAtTime { get; set; }
    public string? CarInterestAtTime { get; set; }
    public string Language { get; set; } = string.Empty;
    public float Distance { get; set; }
}