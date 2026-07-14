namespace PantauLead.Application.Common.Interfaces;

/// <summary>
/// Provider-agnostic LLM generation service. Implementation calls DeepSeek Chat API.
/// Replaceable with any OpenAI-compatible API provider.
/// </summary>
public interface IDeepSeekService
{
    /// <summary>
    /// Generate a completion from the given prompt (system + user messages).
    /// Returns the generated text.
    /// </summary>
    Task<DeepSeekResponse> GenerateAsync(DeepSeekRequest request, CancellationToken ct = default);
}

public class DeepSeekRequest
{
    public string SystemPrompt { get; set; } = string.Empty;
    public string UserPrompt { get; set; } = string.Empty;
    public double Temperature { get; set; } = 0.1; // low temperature for grounded answers
    public int MaxTokens { get; set; } = 1024;

    /// <summary>
    /// Estimated input tokens (for logging/tracking).
    /// Populated by caller before sending.
    /// </summary>
    public int EstimatedInputTokens { get; set; }
}

public class DeepSeekResponse
{
    public string Content { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}