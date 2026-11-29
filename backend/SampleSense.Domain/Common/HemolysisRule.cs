using SampleSense.Domain.Enums;

namespace SampleSense.Domain.Common;

/// <summary>
/// The ONE implementation of the agreed rule-derived hemolysis status (dataset/README.md, decision 1-2).
/// The same rule is enforced in the database by CK_HemolysisResults_StatusMatchesRule.
/// This is NOT a laboratory rejection decision.
/// </summary>
public static class HemolysisRule
{
    public const string Description = "HI >= OrderableThreshold";

    /// <summary>Order level: HI >= threshold => ThresholdExceeded. Missing HI or threshold => Unknown.</summary>
    public static HemolysisBasedStatus Evaluate(decimal? hemolysisIndex, decimal? threshold) =>
        hemolysisIndex is null || threshold is null
            ? HemolysisBasedStatus.Unknown
            : hemolysisIndex >= threshold
                ? HemolysisBasedStatus.ThresholdExceeded
                : HemolysisBasedStatus.BelowThreshold;

    /// <summary>
    /// Specimen level: ThresholdExceeded if any order exceeded; BelowThreshold only if every order has a
    /// known result below its threshold; otherwise Unknown. A null entry means the order has no result yet.
    /// </summary>
    public static HemolysisBasedStatus ForSpecimen(IReadOnlyCollection<HemolysisBasedStatus?> orderStatuses)
    {
        if (orderStatuses.Any(s => s == HemolysisBasedStatus.ThresholdExceeded))
            return HemolysisBasedStatus.ThresholdExceeded;

        return orderStatuses.Count > 0 && orderStatuses.All(s => s == HemolysisBasedStatus.BelowThreshold)
            ? HemolysisBasedStatus.BelowThreshold
            : HemolysisBasedStatus.Unknown;
    }

    /// <summary>Same specimen-level rule, from two aggregate flags (used by database queries).</summary>
    public static HemolysisBasedStatus ForSpecimen(bool anyExceeded, bool allBelow) =>
        anyExceeded ? HemolysisBasedStatus.ThresholdExceeded
        : allBelow ? HemolysisBasedStatus.BelowThreshold
        : HemolysisBasedStatus.Unknown;
}
