using System.ComponentModel.DataAnnotations;

namespace SampleSense.Application.DTOs.Thresholds;

/// <summary>An HI redraw threshold version. IsBaseline = no known start date (imported source value).</summary>
public sealed record ThresholdDto(
    int Id, int OrderableId, string OrderableName, decimal ThresholdValue,
    DateOnly? EffectiveFrom, DateOnly? EffectiveTo, bool IsBaseline, string? Notes);

/// <summary>Creates a NEW threshold version. The current version is closed automatically; nothing is overwritten.</summary>
public sealed record CreateThresholdRequest(
    [Required] int? OrderableId,
    [Required, Range(typeof(decimal), "0.01", "999999.99")] decimal? ThresholdValue,
    [Required] DateOnly? EffectiveFrom,
    [StringLength(250)] string? Notes);

public sealed record RedrawCostDto(
    int Id, int EncounterTypeId, string EncounterTypeName, decimal Cost,
    DateOnly? EffectiveFrom, DateOnly? EffectiveTo, bool IsBaseline);

/// <summary>Creates a NEW redraw cost version. The current version is closed automatically.</summary>
public sealed record CreateRedrawCostRequest(
    [Required] int? EncounterTypeId,
    [Required, Range(typeof(decimal), "0", "99999999.99")] decimal? Cost,
    [Required] DateOnly? EffectiveFrom);
