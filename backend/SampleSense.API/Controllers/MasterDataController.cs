using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.MasterData;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

/// <summary>
/// Lookup tables: nursing-units, encounter-types, medical-services, specimen-types, draw-sites, orderables.
/// Any signed-in user can read; only Admin can change. Items are deactivated, never deleted.
/// </summary>
[ApiController]
[Route("api/master-data")]
[Produces("application/json")]
public sealed class MasterDataController(ILookupService lookups) : ControllerBase
{
    /// <summary>The available master-data types.</summary>
    [HttpGet]
    public IReadOnlyList<LookupTypeDto> Types() => lookups.GetTypes();

    [HttpGet("{type}")]
    public Task<IReadOnlyList<LookupItemDto>> List(string type, [FromQuery] bool includeInactive, CancellationToken ct) =>
        lookups.ListAsync(type, includeInactive, ct);

    [HttpGet("{type}/{id:int}")]
    public Task<LookupItemDto> Get(string type, int id, CancellationToken ct) => lookups.GetAsync(type, id, ct);

    [HttpPost("{type}")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    [ProducesResponseType<LookupItemDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(string type, SaveLookupItemRequest request, CancellationToken ct)
    {
        var item = await lookups.CreateAsync(type, request.Name, ct);
        return CreatedAtAction(nameof(Get), new { type, id = item.Id }, item);
    }

    [HttpPut("{type}/{id:int}")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<LookupItemDto> Rename(string type, int id, SaveLookupItemRequest request, CancellationToken ct) =>
        lookups.RenameAsync(type, id, request.Name, ct);

    [HttpPut("{type}/{id:int}/status")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<LookupItemDto> SetStatus(string type, int id, SetActiveRequest request, CancellationToken ct) =>
        lookups.SetActiveAsync(type, id, request.IsActive!.Value, ct);
}
