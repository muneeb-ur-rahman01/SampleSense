using System.ComponentModel.DataAnnotations;

namespace SampleSense.Application.DTOs.Common;

/// <summary>Activate or deactivate a record. Records are deactivated, never deleted.</summary>
public sealed record SetActiveRequest([Required] bool? IsActive);
