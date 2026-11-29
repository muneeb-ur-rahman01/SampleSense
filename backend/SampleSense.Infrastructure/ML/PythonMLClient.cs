using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SampleSense.Application.DTOs.Prediction;
using SampleSense.Application.Interfaces;

namespace SampleSense.Infrastructure.ML;

/// <summary>Bound from the "MLService" configuration section. ApiKey is a secret (user-secrets / environment).</summary>
public sealed class MLServiceOptions
{
    public const string SectionName = "MLService";

    [Required, Url] public string BaseUrl { get; init; } = "http://localhost:8000";
    public string? ApiKey { get; init; }
    [Range(1, 120)] public int TimeoutSeconds { get; init; } = 10;
}

/// <summary>
/// Typed HTTP client for the Python FastAPI ML service.
/// Transport problems are returned as outcomes (Unavailable / Failed) so callers can record them honestly.
/// </summary>
public sealed class PythonMLClient(HttpClient http, ILogger<PythonMLClient> logger) : IMLPredictionClient
{
    public const string ApiKeyHeader = "X-API-Key";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<MLCallResult<MLModelInfoResponse>> GetModelInfoAsync(CancellationToken ct) =>
        SendAsync<MLModelInfoResponse>(new HttpRequestMessage(HttpMethod.Get, "model-info"), ct);

    public Task<MLCallResult<MLPredictionResponse>> PredictAsync(MLPredictionRequest request, CancellationToken ct) =>
        SendAsync<MLPredictionResponse>(new HttpRequestMessage(HttpMethod.Post, "predict")
        {
            Content = JsonContent.Create(request, options: Json),
        }, ct);

    private async Task<MLCallResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(ct);
                logger.LogWarning("ML service {Path} returned {Status}: {Detail}", request.RequestUri, (int)response.StatusCode, detail);
                return response.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout
                    ? MLCallResult<T>.Unavailable($"ML service unavailable (HTTP {(int)response.StatusCode}).")
                    : MLCallResult<T>.Failed($"ML service returned HTTP {(int)response.StatusCode}.");
            }

            var payload = await response.Content.ReadFromJsonAsync<T>(Json, ct);
            return payload is null ? MLCallResult<T>.Failed("ML service returned an empty response.") : MLCallResult<T>.Ok(payload);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "ML service is unreachable");
            return MLCallResult<T>.Unavailable("ML service is unreachable.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("ML service request timed out");
            return MLCallResult<T>.Unavailable("ML service did not respond in time.");
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "ML service returned an invalid response");
            return MLCallResult<T>.Failed("ML service returned an invalid response.");
        }
    }
}
