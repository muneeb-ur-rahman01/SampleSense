using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SampleSense.API.Extensions;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Prediction;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

/// <summary>
/// ML predictions. A prediction is stored with its model version and timestamp and is never a laboratory result.
/// If the ML service is unavailable the stored record says so (status ServiceUnavailable) - nothing is fabricated.
/// </summary>
[ApiController]
[Produces("application/json")]
public sealed class PredictionsController(IPredictionService predictions) : ControllerBase
{
    /// <summary>Request a collection-time hemolysis risk prediction for a specimen.</summary>
    [HttpPost("api/specimens/{specimenId:int}/predictions")]
    [Authorize(Policy = AppPolicies.LabStaff)]
    [EnableRateLimiting(RateLimitPolicies.MlPrediction)]
    [ProducesResponseType<PredictionDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> RequestPrediction(int specimenId, CancellationToken ct)
    {
        var prediction = await predictions.RequestAsync(specimenId, User.GetUserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = prediction.Id }, prediction);
    }

    [HttpGet("api/predictions")]
    public Task<PagedResult<PredictionDto>> Search([FromQuery] PredictionQuery query, CancellationToken ct) =>
        predictions.SearchAsync(query, ct);

    [HttpGet("api/predictions/{id:long}")]
    public Task<PredictionDetailDto> Get(long id, CancellationToken ct) => predictions.GetAsync(id, ct);

    [HttpPost("api/predictions/{id:long}/feedback")]
    [Authorize(Policy = AppPolicies.LabStaff)]
    [ProducesResponseType<PredictionFeedbackDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddFeedback(long id, CreatePredictionFeedbackRequest request, CancellationToken ct)
    {
        var feedback = await predictions.AddFeedbackAsync(id, request, User.GetUserId(), ct);
        return StatusCode(StatusCodes.Status201Created, feedback);
    }
}

/// <summary>ML model version registry. Only the active version's predictions are accepted.</summary>
[ApiController]
[Route("api/ml-models")]
[Produces("application/json")]
public sealed class MLModelsController(IMLModelService models) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<MLModelVersionDto>> List(CancellationToken ct) => models.ListAsync(ct);

    /// <summary>Register the model currently served by the ML service (registered as inactive).</summary>
    [HttpPost("sync")]
    [EnableRateLimiting(RateLimitPolicies.MlPrediction)]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<MLModelVersionDto> Sync(CancellationToken ct) => models.SyncFromServiceAsync(ct);

    [HttpPut("{id:int}/activate")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<MLModelVersionDto> Activate(int id, CancellationToken ct) => models.ActivateAsync(id, ct);

    [HttpPut("{id:int}/deactivate")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public Task<MLModelVersionDto> Deactivate(int id, CancellationToken ct) => models.DeactivateAsync(id, ct);
}
