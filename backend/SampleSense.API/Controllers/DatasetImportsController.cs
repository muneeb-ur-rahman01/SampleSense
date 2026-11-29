using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SampleSense.API.Extensions;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.DatasetImport;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

/// <summary>Dataset import runs and lineage (Admin only).</summary>
[ApiController]
[Route("api/dataset-imports")]
[Authorize(Policy = AppPolicies.AdminOnly)]
[Produces("application/json")]
public sealed class DatasetImportsController(IDatasetImportService imports) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<DatasetImportDto>> List(CancellationToken ct) => imports.ListAsync(ct);

    /// <summary>
    /// Import the cleaned Kaggle dataset from the configured processed folder (run clean_data.py first).
    /// All-or-nothing; the run is recorded in DatasetImports either way.
    /// </summary>
    [HttpPost("kaggle")]
    [EnableRateLimiting(RateLimitPolicies.DatasetImport)]
    [ProducesResponseType<DatasetImportDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ImportKaggle(CancellationToken ct)
    {
        var run = await imports.ImportKaggleDatasetAsync(User.GetUserId(), ct);
        return StatusCode(StatusCodes.Status201Created, run);
    }
}
