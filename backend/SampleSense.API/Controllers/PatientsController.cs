using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Patient;
using SampleSense.Application.DTOs.Reports;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

[ApiController]
[Route("api/patients")]
[Produces("application/json")]
public sealed class PatientsController(IPatientService patients) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<PatientDto>> Search([FromQuery] PatientQuery query, CancellationToken ct) =>
        patients.SearchAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<PatientDto> Get(int id, CancellationToken ct) => patients.GetAsync(id, ct);

    [HttpPost]
    [Authorize(Policy = AppPolicies.LabStaff)]
    [ProducesResponseType<PatientDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreatePatientRequest request, CancellationToken ct)
    {
        var patient = await patients.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = patient.Id }, patient);
    }
}

[ApiController]
[Route("api/collectors")]
[Produces("application/json")]
public sealed class CollectorsController(ICollectorService collectors, IReportService reports) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<CollectorDto>> Search([FromQuery] CollectorQuery query, CancellationToken ct) =>
        collectors.SearchAsync(query, ct);

    /// <summary>Collector exceedance statistics (managers only: this is staff-related data).</summary>
    [HttpGet("analytics")]
    [Authorize(Policy = AppPolicies.Managers)]
    public Task<CollectorAnalyticsDto> Analytics([FromQuery] CollectorAnalyticsQuery query, CancellationToken ct) =>
        reports.GetCollectorAnalyticsAsync(query, ct);

    [HttpGet("{id:int}/analytics")]
    [Authorize(Policy = AppPolicies.Managers)]
    public Task<CollectorDetailDto> Detail(int id, CancellationToken ct) => reports.GetCollectorDetailAsync(id, ct);

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<CollectorDto> Update(int id, UpdateCollectorRequest request, CancellationToken ct) =>
        collectors.UpdateAsync(id, request, ct);

    [HttpPut("{id:int}/status")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<CollectorDto> SetStatus(int id, Application.DTOs.Common.SetActiveRequest request, CancellationToken ct) =>
        collectors.SetActiveAsync(id, request.IsActive!.Value, ct);
}
