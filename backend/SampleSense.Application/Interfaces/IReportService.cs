using SampleSense.Application.DTOs.Audit;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Reports;

namespace SampleSense.Application.Interfaces;

public interface IReportService
{
    Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct);
    Task<HemolysisReportDto> GetHemolysisReportAsync(HemolysisReportQuery query, CancellationToken ct);
    Task<RedrawCostReportDto> GetRedrawCostReportAsync(CancellationToken ct);
    Task<CollectorAnalyticsDto> GetCollectorAnalyticsAsync(CollectorAnalyticsQuery query, CancellationToken ct);
    Task<CollectorDetailDto> GetCollectorDetailAsync(int collectorId, CancellationToken ct);
}

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogQuery query, CancellationToken ct);

    /// <summary>Writes an explicit audit event (e.g. login), outside of entity change tracking.</summary>
    Task WriteEventAsync(string action, string entityName, string? entityId, Guid? userId, object? details, CancellationToken ct);
}
