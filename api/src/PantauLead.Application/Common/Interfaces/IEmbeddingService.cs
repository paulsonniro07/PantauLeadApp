namespace PantauLead.Application.Common.Interfaces;

/// <summary>
/// Provider-agnostic embedding service. Implementation is in Infrastructure.
/// Currently uses BAAI/bge-m3 on HuggingFace Inference Endpoint (1024 dimensions).
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Embedding dimension for the underlying model.
    /// bge-m3 = 1024, multilingual-e5-large = 1024.
    /// </summary>
    const int Dimension = 1024;

    /// <summary>
    /// Generate an embedding vector for the given text.
    /// </summary>
    Task<float[]> EmbedAsync(string text, CancellationToken ct = default);

    /// <summary>
    /// Generate embeddings for multiple texts in one batch call.
    /// </summary>
    Task<float[][]> EmbedBatchAsync(string[] texts, CancellationToken ct = default);
}