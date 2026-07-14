using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PantauLead.Application.Common.Interfaces;

namespace PantauLead.Infrastructure.Ai;

/// <summary>
/// Embedding service using BAAI/bge-m3 via HuggingFace Inference Endpoint.
/// Provider-agnostic — implements IEmbeddingService from Application layer.
/// Dimension: 1024 (confirmed from BAAI/bge-m3 model card).
/// </summary>
public class HuggingFaceEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HuggingFaceEmbeddingService> _logger;
    private readonly string _endpointUrl;
    private readonly string _apiKey;

    public HuggingFaceEmbeddingService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<HuggingFaceEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _endpointUrl = configuration["HuggingFace:EmbeddingEndpoint"]
            ?? throw new InvalidOperationException("HuggingFace:EmbeddingEndpoint is not configured");
        _apiKey = configuration["HuggingFace:ApiKey"]
            ?? throw new InvalidOperationException("HuggingFace:ApiKey is not configured");

        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        var result = await EmbedBatchAsync([text], ct);
        return result[0];
    }

    public async Task<float[][]> EmbedBatchAsync(string[] texts, CancellationToken ct = default)
    {
        var request = new EmbeddingRequest { Inputs = texts };
        var response = await _httpClient.PostAsJsonAsync(_endpointUrl, request, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<float[][]>(cancellationToken: ct);
        if (result == null || result.Length == 0)
            throw new InvalidOperationException("Embedding service returned empty response");

        _logger.LogDebug("Embedded {Count} texts (dimension: {Dim})", result.Length, result[0].Length);
        return result;
    }
}

public class EmbeddingRequest
{
    [JsonPropertyName("inputs")]
    public string[] Inputs { get; set; } = [];
}