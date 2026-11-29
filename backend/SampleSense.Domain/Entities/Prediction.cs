using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Domain.Entities;

/// <summary>
/// ML prediction history, stored independently of laboratory results and actual outcomes.
/// Risk fields may only be populated when PredictionStatus == Completed (enforced in the database).
/// </summary>
public class Prediction : AuditableEntity
{
    public long Id { get; set; }

    public int SpecimenId { get; set; }
    public Specimen Specimen { get; set; } = null!;

    public int? MLModelVersionId { get; set; }
    public MLModelVersion? MLModelVersion { get; set; }

    public PredictionStatus PredictionStatus { get; set; } = PredictionStatus.Pending;
    public RiskLevel? PredictedRiskLevel { get; set; }
    public decimal? RiskProbability { get; set; }
    public PredictedRedrawRisk PredictedRedrawRisk { get; set; } = PredictedRedrawRisk.Unknown;

    /// <summary>Exact features sent to the ML service, kept for reproducibility.</summary>
    public string InputFeaturesJson { get; set; } = "{}";
    public string? ErrorMessage { get; set; }

    public Guid RequestedByUserId { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ICollection<PredictionFeedback> Feedback { get; set; } = new List<PredictionFeedback>();
}
