using System.Text.Json;
using SampleSense.Application.DTOs.Prediction;
using SampleSense.Application.Interfaces;

namespace SampleSense.Tests.IntegrationTests;

/// <summary>Stand-in for the Python ML service so integration tests control its behaviour.</summary>
public sealed class FakeMLClient : IMLPredictionClient
{
    public MLCallOutcome Outcome { get; set; } = MLCallOutcome.Unavailable;
    public string ModelVersion { get; set; } = "test-model-1.0.0";
    public string ArtifactSha256 { get; set; } = new('b', 64);
    public bool IsCalibrated { get; set; } = true;
    public string RiskLevel { get; set; } = "High";
    public decimal? RiskProbability { get; set; } = 0.12345m;
    public MLPredictionRequest? LastRequest { get; private set; }

    public Task<MLCallResult<MLModelInfoResponse>> GetModelInfoAsync(CancellationToken ct) =>
        Task.FromResult(Outcome == MLCallOutcome.Success
            ? MLCallResult<MLModelInfoResponse>.Ok(new MLModelInfoResponse(
                ModelVersion, "LogisticRegression", "Rule-derived specimen ThresholdExceeded", "fs-v1", IsCalibrated,
                new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), JsonDocument.Parse("""{"prAuc":0.05}""").RootElement,
                ArtifactSha256, "test model"))
            : MLCallResult<MLModelInfoResponse>.Unavailable("down"));

    public Task<MLCallResult<MLPredictionResponse>> PredictAsync(MLPredictionRequest request, CancellationToken ct)
    {
        LastRequest = request;
        return Task.FromResult(Outcome switch
        {
            MLCallOutcome.Success => MLCallResult<MLPredictionResponse>.Ok(new MLPredictionResponse(
                ModelVersion, "Completed", RiskLevel, RiskProbability, "True", IsCalibrated, null)),
            MLCallOutcome.Failed => MLCallResult<MLPredictionResponse>.Failed("boom"),
            _ => MLCallResult<MLPredictionResponse>.Unavailable("ML service is unreachable."),
        });
    }
}
