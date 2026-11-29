using System.ComponentModel.DataAnnotations;
using SampleSense.Application.DTOs.Common;

namespace SampleSense.Application.DTOs.Reports;

/// <summary>Counts of the RULE-DERIVED hemolysis status (HI >= threshold).</summary>
public sealed record StatusCountsDto(int Total, int ThresholdExceeded, int BelowThreshold, int Unknown)
{
    /// <summary>ThresholdExceeded / (ThresholdExceeded + BelowThreshold); null when nothing is known.</summary>
    public double? ExceededRate =>
        ThresholdExceeded + BelowThreshold == 0 ? null : (double)ThresholdExceeded / (ThresholdExceeded + BelowThreshold);
}

/// <summary>Counts of VERIFIED laboratory outcomes. NotRecorded = no outcome verified yet.</summary>
public sealed record OutcomeCountsDto(int Accepted, int Rejected, int Pending, int NotApplicable, int NotRecorded);

public sealed record NamedCountDto(string Name, int Count);

public sealed record GroupStatusDto(string Group, StatusCountsDto Counts);

public sealed record DayTrendDto(int DayOfMonth, int Specimens, int ThresholdExceeded);

public sealed record DashboardSummaryDto(
    int Patients,
    int Specimens,
    int Orders,
    int SpecimensWithSourceConflict,
    StatusCountsDto SpecimenHemolysisStatus,
    StatusCountsDto OrderHemolysisStatus,
    OutcomeCountsDto ActualOutcomes,
    IReadOnlyList<NamedCountDto> PredictionsByStatus,
    IReadOnlyList<NamedCountDto> CompletedPredictionsByRiskLevel,
    string? ActiveModelVersion,
    DateTime? LastImportCompletedAt,
    IReadOnlyList<GroupStatusDto> ByEncounterType,
    IReadOnlyList<GroupStatusDto> TopOrderablesByExceeded,
    IReadOnlyList<DayTrendDto> ByDayOfMonth);

public enum HemolysisReportGrouping
{
    EncounterType,
    NursingUnit,
    MedicalService,
    SpecimenType,
    Orderable,
}

public sealed class HemolysisReportQuery
{
    [Required] public HemolysisReportGrouping GroupBy { get; init; } = HemolysisReportGrouping.EncounterType;
    public int? EncounterTypeId { get; init; }
    public int? NursingUnitId { get; init; }
}

/// <summary>Level: "Specimen" (any order exceeded) or "Order" (per orderable).</summary>
public sealed record HemolysisReportDto(HemolysisReportGrouping GroupBy, string Level, string Basis, IReadOnlyList<GroupStatusDto> Rows);

/// <summary>
/// Redraw and cost estimates per encounter type.
/// EstimatedRuleDerived* uses rule-derived exceedances (NOT confirmed redraws).
/// VerifiedRejected* uses verified laboratory rejections only.
/// Cost = redraw cost currently in effect for the encounter type (currency not stated by the source).
/// </summary>
public sealed record RedrawCostRowDto(
    string EncounterType,
    int Specimens,
    int RuleDerivedExceeded,
    int VerifiedRejected,
    decimal? CurrentRedrawCost,
    decimal? EstimatedRuleDerivedCost,
    decimal? VerifiedRejectedCost);

public sealed record RedrawCostReportDto(IReadOnlyList<RedrawCostRowDto> Rows, string Note);

public sealed class CollectorAnalyticsQuery : PageQuery
{
    /// <summary>Collectors with fewer specimens are excluded: their rates are too uncertain to compare.</summary>
    [Range(1, 100000)] public int MinSpecimens { get; init; } = 30;
    [StringLength(50)] public string? Search { get; init; }

    /// <summary>"rate" (default, by Wilson lower bound) or "specimens".</summary>
    public string SortBy { get; init; } = "rate";
}

/// <summary>
/// Collector exceedance statistics (rule-derived). The 95% Wilson interval shows uncertainty;
/// ranking uses the lower bound so small samples are not unfairly ranked as worst.
/// </summary>
public sealed record CollectorStatsDto(
    int CollectorId, string Code, string? DisplayName, int Specimens, int ThresholdExceeded, int BelowThreshold,
    double? ExceededRate, double? RateLower95, double? RateUpper95);

public sealed record CollectorAnalyticsDto(PagedResult<CollectorStatsDto> Collectors, double? OverallExceededRate, int MinSpecimens, string Note);

public sealed record CollectorDetailDto(CollectorStatsDto Stats, IReadOnlyList<GroupStatusDto> ByEncounterType, IReadOnlyList<GroupStatusDto> ByOrderable, double? OverallExceededRate);
