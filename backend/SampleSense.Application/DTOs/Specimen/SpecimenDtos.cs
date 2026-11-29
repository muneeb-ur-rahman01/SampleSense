using System.ComponentModel.DataAnnotations;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Application.DTOs.Specimen;

/// <summary>
/// List row. HemolysisBasedStatus is RULE-DERIVED (HI >= threshold) at specimen level;
/// ActualSampleStatus is the VERIFIED laboratory outcome (null until verified). They are never merged.
/// </summary>
public sealed record SpecimenSummaryDto(
    int Id,
    string SpecimenCode,
    string PatientCode,
    string EncounterType,
    string NursingUnit,
    string? CollectorCode,
    DateOnly? CollectionDate,
    int CollectionDayOfMonth,
    TimeOnly CollectionTime,
    int OrderCount,
    HemolysisBasedStatus HemolysisBasedStatus,
    ActualSampleStatus? ActualSampleStatus,
    bool HasSourceDataConflict,
    bool IsImported);

public sealed record HemolysisResultDto(
    int Id,
    decimal? HemolysisIndex,
    decimal? AppliedThresholdValue,
    HemolysisBasedStatus HemolysisBasedStatus,
    string StatusRule,
    string StatusBasis,
    ResultSource ResultSource,
    DateTime CreatedAt)
{
    public const string RuleDerivedBasis = "RuleDerived";
}

public sealed record SpecimenOrderDto(
    int Id, string OrderCode, int OrderableId, string Orderable, bool HasSourceDataConflict, HemolysisResultDto? Result);

public sealed record ActualOutcomeDto(
    ActualSampleStatus? Status, string? Reason, Guid? VerifiedByUserId, string? VerifiedByName, DateTime? VerifiedAt);

public sealed record SpecimenDetailDto(
    int Id,
    string SpecimenCode,
    int PatientId,
    string PatientCode,
    Sex PatientSex,
    int? PatientAgeYears,
    AgeCategory PatientAgeCategory,
    string SpecimenType,
    string? DrawSite,
    string NursingUnit,
    string EncounterType,
    string MedicalService,
    int? CollectorId,
    string? CollectorCode,
    DateOnly? CollectionDate,
    int CollectionDayOfMonth,
    TimeOnly CollectionTime,
    HemolysisBasedStatus HemolysisBasedStatus,
    string HemolysisStatusBasis,
    ActualOutcomeDto ActualOutcome,
    bool HasSourceDataConflict,
    int? DatasetImportId,
    IReadOnlyList<SpecimenOrderDto> Orders,
    DateTime CreatedAt);

public sealed class SpecimenQuery : PageQuery
{
    /// <summary>Specimen or patient code prefix.</summary>
    [StringLength(50)] public string? Search { get; init; }
    public int? EncounterTypeId { get; init; }
    public int? NursingUnitId { get; init; }
    public int? CollectorId { get; init; }
    public int? PatientId { get; init; }
    public HemolysisBasedStatus? HemolysisStatus { get; init; }
    public ActualSampleStatus? ActualStatus { get; init; }

    /// <summary>true = only specimens without a verified outcome yet.</summary>
    public bool? AwaitingOutcome { get; init; }
    public bool? HasSourceDataConflict { get; init; }
}

public sealed record CreateSpecimenOrderRequest(
    [Required, StringLength(50, MinimumLength = 1), RegularExpression(ValidationPatterns.Code, ErrorMessage = ValidationPatterns.CodeMessage)] string OrderCode,
    [Required] int? OrderableId);

public sealed record CreateSpecimenRequest(
    [Required, StringLength(50, MinimumLength = 1), RegularExpression(ValidationPatterns.Code, ErrorMessage = ValidationPatterns.CodeMessage)] string SpecimenCode,
    [Required] int? PatientId,
    int? CollectorId,
    [Required] int? SpecimenTypeId,
    int? DrawSiteId,
    [Required] int? NursingUnitId,
    [Required] int? EncounterTypeId,
    [Required] int? MedicalServiceId,
    [Range(0, 120)] int? PatientAgeYears,
    [Required] AgeCategory? PatientAgeCategory,
    [Required] DateOnly? CollectionDate,
    [Required] TimeOnly? CollectionTime,
    [Required, MinLength(1), MaxLength(50)] IReadOnlyList<CreateSpecimenOrderRequest> Orders);

/// <summary>Post-collection HI measurement for one order. Results are never overwritten.</summary>
public sealed record RecordHemolysisResultRequest([Required, Range(typeof(decimal), "0", "100000")] decimal? HemolysisIndex);

/// <summary>Records a VERIFIED laboratory outcome. Never set from a prediction.</summary>
public sealed record SetActualOutcomeRequest(
    [Required] ActualSampleStatus? Status,
    [StringLength(250)] string? Reason);

/// <summary>Order-level hemolysis result row (rule-derived status).</summary>
public sealed record HemolysisResultRowDto(
    int ResultId, int SpecimenOrderId, string OrderCode, int SpecimenId, string SpecimenCode, string Orderable,
    string EncounterType, decimal? HemolysisIndex, decimal? AppliedThresholdValue,
    HemolysisBasedStatus HemolysisBasedStatus, ResultSource ResultSource, DateTime CreatedAt);

public sealed class HemolysisResultQuery : PageQuery
{
    public HemolysisBasedStatus? Status { get; init; }
    public int? OrderableId { get; init; }
    public int? EncounterTypeId { get; init; }
    public ResultSource? Source { get; init; }
    [StringLength(50)] public string? Search { get; init; }
}
