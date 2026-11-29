using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Domain.Entities;

/// <summary>
/// Post-collection hemolysis measurement for one order.
/// HemolysisBasedStatus is RULE-DERIVED from the applied threshold; it is not a laboratory rejection.
/// </summary>
public class HemolysisResult : AuditableEntity
{
    public const string DefaultStatusRule = HemolysisRule.Description;

    public int Id { get; set; }

    public int SpecimenOrderId { get; set; }
    public SpecimenOrder SpecimenOrder { get; set; } = null!;

    public decimal? HemolysisIndex { get; set; }

    // Snapshot of the threshold used, so later threshold changes never alter past results.
    public int? HemolysisThresholdId { get; set; }
    public HemolysisThreshold? HemolysisThreshold { get; set; }
    public decimal? AppliedThresholdValue { get; set; }

    public HemolysisBasedStatus HemolysisBasedStatus { get; set; } = HemolysisBasedStatus.Unknown;
    public string StatusRule { get; set; } = DefaultStatusRule;

    public ResultSource ResultSource { get; set; }
    public Guid? EnteredByUserId { get; set; }
}
