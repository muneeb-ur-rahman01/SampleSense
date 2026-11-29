using SampleSense.Domain.Common;

namespace SampleSense.Domain.Entities;

/// <summary>
/// HI redraw threshold for an orderable.
/// EffectiveFrom = null means a baseline value with no known start date (e.g. the Kaggle source values).
/// </summary>
public class HemolysisThreshold : AuditableEntity, IEffectiveDated
{
    public int Id { get; set; }

    public int OrderableId { get; set; }
    public Orderable Orderable { get; set; } = null!;

    public decimal ThresholdValue { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? Notes { get; set; }
    public Guid? CreatedByUserId { get; set; }
}
