using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Prediction;

namespace SampleSense.Application.Interfaces;

public interface IPredictionService
{
    /// <summary>
    /// Requests a prediction for a specimen and stores it. If the ML service is unavailable or fails,
    /// the stored record says so - a prediction is never fabricated.
    /// </summary>
    Task<PredictionDto> RequestAsync(int specimenId, Guid requestedByUserId, CancellationToken ct);

    Task<PagedResult<PredictionDto>> SearchAsync(PredictionQuery query, CancellationToken ct);
    Task<PredictionDetailDto> GetAsync(long id, CancellationToken ct);
    Task<PredictionFeedbackDto> AddFeedbackAsync(long predictionId, CreatePredictionFeedbackRequest request, Guid userId, CancellationToken ct);
}

public interface IMLModelService
{
    Task<IReadOnlyList<MLModelVersionDto>> ListAsync(CancellationToken ct);

    /// <summary>Reads the model currently served by the ML service and registers it (inactive) if new.</summary>
    Task<MLModelVersionDto> SyncFromServiceAsync(CancellationToken ct);

    /// <summary>Makes a registered version the only active one. Predictions from other versions are refused.</summary>
    Task<MLModelVersionDto> ActivateAsync(int id, CancellationToken ct);

    Task<MLModelVersionDto> DeactivateAsync(int id, CancellationToken ct);
}

/// <summary>HTTP client for the Python ML service. Never throws for transport errors; returns an outcome instead.</summary>
public interface IMLPredictionClient
{
    Task<MLCallResult<MLModelInfoResponse>> GetModelInfoAsync(CancellationToken ct);
    Task<MLCallResult<MLPredictionResponse>> PredictAsync(MLPredictionRequest request, CancellationToken ct);
}

/// <summary>The current request's user and correlation id (implemented in the API layer).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? CorrelationId { get; }
}
