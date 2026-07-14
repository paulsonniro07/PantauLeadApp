using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PantauLead.Application.Common.Interfaces;

namespace PantauLead.Infrastructure.Ai;

/// <summary>
/// DeepSeek Chat API implementation.
/// Uses OpenAI-compatible API format (DeepSeek's API is OpenAI-compatible).
/// </summary>
public class DeepSeekChatService : IDeepSeekService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DeepSeekChatService> _logger;
    private readonly string _apiKey;
    private readonly string _model;

    public DeepSeekChatService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<DeepSeekChatService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["DeepSeek:ApiKey"]
            ?? throw new InvalidOperationException("DeepSeek:ApiKey is not configured");
        _model = configuration["DeepSeek:Model"] ?? "deepseek-chat";
    }

    public async Task<DeepSeekResponse> GenerateAsync(DeepSeekRequest request, CancellationToken ct = default)
    {
        var messages = new[]
        {
            new { role = "system", content = request.SystemPrompt },
            new { role = "user", content = request.UserPrompt }
        };

        var body = new
        {
            model = _model,
            messages,
            temperature = request.Temperature,
            max_tokens = request.MaxTokens
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.deepseek.com/v1/chat/completions");
        httpRequest.Headers.Add("Authorization", $"Bearer {_apiKey}");
        httpRequest.Content = JsonContent.Create(body);

        // Log the full prompt for debugging (at Debug level, no PII)
        _logger.LogDebug("DeepSeek request: model={Model}, input_tokens_est={Tokens}, temperature={Temp}",
            _model, request.EstimatedInputTokens, request.Temperature);

        var response = await _httpClient.SendAsync(httpRequest, ct);
        var json = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("DeepSeek API error: {Status} {Body}", response.StatusCode, json);
            return new DeepSeekResponse
            {
                Success = false,
                ErrorMessage = $"DeepSeek API returned {response.StatusCode}"
            };
        }

        var result = JsonSerializer.Deserialize<DeepSeekApiResponse>(json, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        });

        if (result?.Choices == null || result.Choices.Length == 0)
        {
            return new DeepSeekResponse { Success = false, ErrorMessage = "No choices returned" };
        }

        var usage = result.Usage;

        _logger.LogInformation(
            "DeepSeek call: input_tokens={Input}, output_tokens={Output}, total_tokens={Total}",
            usage?.PromptTokens ?? 0, usage?.CompletionTokens ?? 0, usage?.TotalTokens ?? 0);

        return new DeepSeekResponse
        {
            Content = result.Choices[0].Message.Content,
            InputTokens = usage?.PromptTokens ?? 0,
            OutputTokens = usage?.CompletionTokens ?? 0,
            Success = true
        };
    }
}

public class DeepSeekApiResponse
{
    public Choice[]? Choices { get; set; }
    public UsageInfo? Usage { get; set; }
}

public class Choice
{
    public MessageContent? Message { get; set; }
}

public class MessageContent
{
    public string Content { get; set; } = string.Empty;
}

public class UsageInfo
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; set; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }
}