using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SampleSense.API.Extensions;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Thresholds;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

/// <summary>HI redraw thresholds per orderable, with effective-dated history.</summary>
[ApiController]
[Route("api/thresholds")]
[Produces("application/json")]
public sealed class ThresholdsController(IThresholdService thresholds, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ThresholdDto>> List([FromQuery] int? orderableId, CancellationToken ct) =>
        thresholds.ListAsync(orderableId, ct);

    /// <summary>The threshold in effect for an orderable on a date (default: today, UTC).</summary>
    [HttpGet("in-effect")]
    [ProducesResponseType<ThresholdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> InEffect([FromQuery] int orderableId, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        var onDate = date ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var threshold = await thresholds.GetInEffectAsync(orderableId, onDate, ct);
        return threshold is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: $"No threshold is in effect on {onDate:yyyy-MM-dd}.")
            : Ok(threshold);
    }

    /// <summary>Create a new threshold version. The current version is closed on EffectiveFrom.</summary>
    [HttpPost]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    [ProducesResponseType<ThresholdDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateThresholdRequest request, CancellationToken ct)
    {
        var created = await thresholds.CreateVersionAsync(request, User.GetUserId(), ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}

/// <summary>Redraw costs per encounter type, with effective-dated history.</summary>
[ApiController]
[Route("api/redraw-costs")]
[Produces("application/json")]
public sealed class RedrawCostsController(IRedrawCostService costs, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<RedrawCostDto>> List([FromQuery] int? encounterTypeId, CancellationToken ct) =>
        costs.ListAsync(encounterTypeId, ct);

    [HttpGet("in-effect")]
    [ProducesResponseType<RedrawCostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> InEffect([FromQuery] int encounterTypeId, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        var onDate = date ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var cost = await costs.GetInEffectAsync(encounterTypeId, onDate, ct);
        return cost is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: $"No redraw cost is in effect on {onDate:yyyy-MM-dd}.")
            : Ok(cost);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    [ProducesResponseType<RedrawCostDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateRedrawCostRequest request, CancellationToken ct)
    {
        var created = await costs.CreateVersionAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}
