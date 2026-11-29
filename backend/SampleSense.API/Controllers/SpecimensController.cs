using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SampleSense.API.Extensions;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Specimen;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

/// <summary>
/// Specimens, their orders and results.
/// HemolysisBasedStatus is RULE-DERIVED; ActualOutcome is the VERIFIED laboratory outcome. They are kept separate.
/// </summary>
[ApiController]
[Route("api/specimens")]
[Produces("application/json")]
public sealed class SpecimensController(ISpecimenService specimens) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<SpecimenSummaryDto>> Search([FromQuery] SpecimenQuery query, CancellationToken ct) =>
        specimens.SearchAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<SpecimenDetailDto> Get(int id, CancellationToken ct) => specimens.GetAsync(id, ct);

    /// <summary>Register a collected specimen with its laboratory orders.</summary>
    [HttpPost]
    [Authorize(Policy = AppPolicies.LabStaff)]
    [ProducesResponseType<SpecimenDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateSpecimenRequest request, CancellationToken ct)
    {
        var specimen = await specimens.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = specimen.Id }, specimen);
    }

    /// <summary>Record the VERIFIED laboratory outcome (Accepted / Rejected / Pending / NotApplicable).</summary>
    [HttpPut("{id:int}/actual-outcome")]
    [Authorize(Policy = AppPolicies.OutcomeVerifiers)]
    public Task<SpecimenDetailDto> SetActualOutcome(int id, SetActualOutcomeRequest request, CancellationToken ct) =>
        specimens.SetActualOutcomeAsync(id, request, User.GetUserId(), ct);
}

[ApiController]
[Route("api/specimen-orders")]
[Produces("application/json")]
public sealed class SpecimenOrdersController(IHemolysisService hemolysis) : ControllerBase
{
    /// <summary>Record the measured hemolysis index for an order. A recorded result is never overwritten.</summary>
    [HttpPost("{orderId:int}/hemolysis-result")]
    [Authorize(Policy = AppPolicies.LabStaff)]
    [ProducesResponseType<HemolysisResultDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordHemolysisResult(int orderId, RecordHemolysisResultRequest request, CancellationToken ct)
    {
        var result = await hemolysis.RecordResultAsync(orderId, request.HemolysisIndex!.Value, User.GetUserId(), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
