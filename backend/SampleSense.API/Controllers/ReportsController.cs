using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Audit;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Reports;
using SampleSense.Application.DTOs.Specimen;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
public sealed class DashboardController(IReportService reports) : ControllerBase
{
    [HttpGet]
    public Task<DashboardSummaryDto> Get(CancellationToken ct) => reports.GetDashboardAsync(ct);
}

/// <summary>Reports. Hemolysis figures are rule-derived; verified outcomes are reported separately.</summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public sealed class ReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("hemolysis")]
    public Task<HemolysisReportDto> Hemolysis([FromQuery] HemolysisReportQuery query, CancellationToken ct) =>
        reports.GetHemolysisReportAsync(query, ct);

    [HttpGet("redraw-costs")]
    public Task<RedrawCostReportDto> RedrawCosts(CancellationToken ct) => reports.GetRedrawCostReportAsync(ct);
}

[ApiController]
[Route("api/hemolysis-results")]
[Produces("application/json")]
public sealed class HemolysisResultsController(IHemolysisService hemolysis) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<HemolysisResultRowDto>> Search([FromQuery] HemolysisResultQuery query, CancellationToken ct) =>
        hemolysis.SearchAsync(query, ct);
}

[ApiController]
[Route("api/audit-logs")]
[Authorize(Policy = AppPolicies.AdminOnly)]
[Produces("application/json")]
public sealed class AuditLogsController(IAuditLogService audit) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<AuditLogDto>> Search([FromQuery] AuditLogQuery query, CancellationToken ct) =>
        audit.SearchAsync(query, ct);
}
