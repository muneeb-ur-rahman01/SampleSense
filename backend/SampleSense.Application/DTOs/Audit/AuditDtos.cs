using System.ComponentModel.DataAnnotations;
using SampleSense.Application.DTOs.Common;

namespace SampleSense.Application.DTOs.Audit;

public sealed record AuditLogDto(
    long Id, Guid? UserId, string? UserName, string Action, string EntityName, string? EntityId,
    string? OldValuesJson, string? NewValuesJson, string? CorrelationId, DateTime OccurredAt);

public sealed class AuditLogQuery : PageQuery
{
    [StringLength(100)] public string? EntityName { get; init; }
    [StringLength(64)] public string? EntityId { get; init; }
    [StringLength(50)] public string? Action { get; init; }
    public Guid? UserId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}
