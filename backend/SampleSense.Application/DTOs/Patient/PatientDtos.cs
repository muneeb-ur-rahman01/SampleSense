using System.ComponentModel.DataAnnotations;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Application.DTOs.Patient;

/// <summary>Minimum-necessary patient data: pseudonymous code and sex only.</summary>
public sealed record PatientDto(int Id, string PatientCode, Sex Sex, int SpecimenCount, DateTime CreatedAt);

public sealed record CreatePatientRequest(
    [Required, StringLength(50, MinimumLength = 1), RegularExpression(ValidationPatterns.Code, ErrorMessage = ValidationPatterns.CodeMessage)] string PatientCode,
    [Required] Sex? Sex);

public sealed class PatientQuery : PageQuery
{
    /// <summary>Patient code prefix.</summary>
    [StringLength(50)] public string? Search { get; init; }
}

public sealed record CollectorDto(int Id, string Code, string? DisplayName, bool IsActive, int SpecimenCount);

public sealed class CollectorQuery : PageQuery
{
    [StringLength(50)] public string? Search { get; init; }
}

public sealed record UpdateCollectorRequest([StringLength(150)] string? DisplayName);
