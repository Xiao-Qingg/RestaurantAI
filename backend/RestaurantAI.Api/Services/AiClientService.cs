using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace RestaurantAI.Api.Services;

public class AiAspectDefinitionDto
{
    [JsonPropertyName("aspect_code")]
    public string AspectCode { get; set; } = string.Empty;
    [JsonPropertyName("aspect_name")]
    public string AspectName { get; set; } = string.Empty;
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

public class AiAnalyzeRequestDto
{
    [JsonPropertyName("review_id")]
    public int? ReviewId { get; set; }
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
    [JsonPropertyName("method")]
    public string Method { get; set; } = "Baseline";
    [JsonPropertyName("allowed_aspects")]
    public List<AiAspectDefinitionDto> AllowedAspects { get; set; } = new();
}

public class AiAspectSentimentItemDto
{
    [JsonPropertyName("sentence_index")]
    public int SentenceIndex { get; set; }
    [JsonPropertyName("sentence_text")]
    public string SentenceText { get; set; } = string.Empty;
    [JsonPropertyName("aspect_code")]
    public string AspectCode { get; set; } = string.Empty;
    [JsonPropertyName("sentiment")]
    public string Sentiment { get; set; } = "Neutral";
    [JsonPropertyName("confidence")]
    public decimal? Confidence { get; set; }
    [JsonPropertyName("evidence_text")]
    public string? EvidenceText { get; set; }
}

public class AiAnalyzeResponseDto
{
    [JsonPropertyName("review_id")]
    public int? ReviewId { get; set; }
    [JsonPropertyName("method")]
    public string Method { get; set; } = "Baseline";
    [JsonPropertyName("model_version")]
    public string ModelVersion { get; set; } = string.Empty;
    [JsonPropertyName("prompt_version")]
    public string? PromptVersion { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = "Failed";
    [JsonPropertyName("sentence_count")]
    public int SentenceCount { get; set; }
    [JsonPropertyName("sentences")]
    public List<string> Sentences { get; set; } = new();
    [JsonPropertyName("items")]
    public List<AiAspectSentimentItemDto> Items { get; set; } = new();
    [JsonPropertyName("latency_ms")]
    public int LatencyMs { get; set; }
    [JsonPropertyName("estimated_cost")]
    public decimal? EstimatedCost { get; set; }
    [JsonPropertyName("raw_response")]
    public string? RawResponse { get; set; }
    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }
}

public class AiServiceStatusDto
{
    public bool ServiceReachable { get; set; }
    [JsonPropertyName("baseline_ready")]
    public bool BaselineReady { get; set; }
    [JsonPropertyName("baseline_version")]
    public string BaselineVersion { get; set; } = string.Empty;
    [JsonPropertyName("llm_provider")]
    public string LlmProvider { get; set; } = string.Empty;
    [JsonPropertyName("llm_model")]
    public string LlmModel { get; set; } = string.Empty;
    [JsonPropertyName("llm_api_key_configured")]
    public bool LlmApiKeyConfigured { get; set; }
    [JsonPropertyName("allow_mock_fallback")]
    public bool AllowMockFallback { get; set; }
    [JsonPropertyName("prompt_version")]
    public string PromptVersion { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}

public class AiClientService
{
    private readonly HttpClient _http;

    public AiClientService(HttpClient http)
    {
        _http = http;
    }

    public async Task<AiServiceStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        try
        {
            var res = await _http.GetFromJsonAsync<AiServiceStatusDto>("/status", ct);
            if (res == null)
            {
                return new AiServiceStatusDto { ServiceReachable = false, ErrorMessage = "Empty response from AI Service" };
            }
            res.ServiceReachable = true;
            return res;
        }
        catch (Exception ex)
        {
            return new AiServiceStatusDto
            {
                ServiceReachable = false,
                ErrorMessage = $"Không kết nối được AI Service: {ex.Message}"
            };
        }
    }

    public async Task<AiAnalyzeResponseDto> AnalyzeAsync(AiAnalyzeRequestDto req, CancellationToken ct = default)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync("/analyze", req, ct);
            resp.EnsureSuccessStatusCode();
            var data = await resp.Content.ReadFromJsonAsync<AiAnalyzeResponseDto>(cancellationToken: ct);
            return data ?? new AiAnalyzeResponseDto
            {
                ReviewId = req.ReviewId,
                Method = req.Method,
                Status = "Failed",
                ErrorMessage = "AI Service trả về phản hồi rỗng."
            };
        }
        catch (Exception ex)
        {
            return new AiAnalyzeResponseDto
            {
                ReviewId = req.ReviewId,
                Method = req.Method,
                ModelVersion = "unreachable",
                Status = "Failed",
                ErrorMessage = $"Lỗi gọi AI Service: {ex.Message}"
            };
        }
    }
}
