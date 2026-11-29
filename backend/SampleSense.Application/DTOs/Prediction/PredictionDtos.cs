using System.ComponentModel.DataAnnotations;
using SampleSense.Application.DTOs.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Application.DTOs.Prediction;

/// <summary>
/// A stored ML prediction. It is NEVER a laboratory result: compare it with the specimen's
/// rule-derived status and verified outcome, which are returned alongside for transparency.
/// </summary>
public sealed record PredictionDto(
    long Id,
    int SpecimenId,
    string SpecimenCode,
    PredictionStatus PredictionStatus,
    RiskLevel? PredictedRiskLevel,
    decimal? RiskProbability,
    PredictedRedrawRisk PredictedRedrawRisk,
    int? MLModelVersionId,
    string? ModelVersion,
    string? ErrorMessage,
    Guid RequestedByUserId,
    string? RequestedByName,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    HemolysisBasedStatus SpecimenHemolysisBasedStatus,
    ActualSampleStatus? SpecimenActualSampleStatus,
    int FeedbackCount);

public sealed record PredictionDetailDto(PredictionDto Prediction, string InputFeaturesJson, IReadOnlyList<PredictionFeedbackDto> Feedback);

public sealed record PredictionFeedbackDto(int Id, Guid SubmittedByUserId, string? SubmittedByName, bool? WasUseful, string? Comment, DateTime CreatedAt);

public sealed record CreatePredictionFeedbackRequest(bool? WasUseful, [StringLength(1000)] string? Comment);

public sealed class PredictionQuery : PageQuery
{
    public int? SpecimenId { get; init; }
    public PredictionStatus? Status { get; init; }
    public RiskLevel? RiskLevel { get; init; }
    public int? MLModelVersionId { get; init; }
}

public sealed record MLModelVersionDto(
    int Id,
    string VersionLabel,
    string Algorithm,
    string TargetDefinition,
    string FeatureSetVersion,
    bool IsCalibrated,
    string MetricsJson,
    string ArtifactSha256,
    DateTime TrainedAt,
    bool IsActive,
    string? Notes,
    int PredictionCount,
    DateTime CreatedAt);
