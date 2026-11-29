using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Prediction;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Services;

/// <summary>
/// Requests and stores ML predictions. Rules:
/// - Only collection-time features are sent (see MLSpecimenFeatures).
/// - Every request is stored, including failures; a prediction is NEVER fabricated.
/// - A result is accepted only from the ACTIVE registered model version.
/// - A probability is stored only when that model version is calibrated.
/// - Predictions never change laboratory results or verified outcomes.
/// </summary>
public sealed class PredictionService(AppDbContext db, IMLPredictionClient mlClient, TimeProvider clock) : IPredictionService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<PredictionDto> RequestAsync(int specimenId, Guid requestedByUserId, CancellationToken ct)
    {
        var source = await db.Specimens.AsNoTracking()
            .Where(s => s.Id == specimenId)
            .Select(s => new
            {
                SpecimenType = s.SpecimenType.Code,
                EncounterType = s.EncounterType.Name,
                NursingUnit = s.NursingUnit.Code,
                MedicalService = s.MedicalService.Name,
                CollectorCode = s.Collector != null ? s.Collector.Code : null,
                Orderables = s.Orders.OrderBy(o => o.Orderable.Name).Select(o => o.Orderable.Name).ToList(),
                s.CollectionDayOfMonth,
                s.CollectionTime,
                s.PatientAgeYears,
                s.PatientAgeCategory,
                s.Patient.Sex,
            })
            .SingleOrDefaultAsync(ct)
            ?? throw NotFoundException.For("Specimen", specimenId);

        var request = new MLPredictionRequest(MLPredictionRequest.CurrentContractVersion, new MLSpecimenFeatures(
            source.SpecimenType, source.EncounterType, source.NursingUnit, source.MedicalService, source.CollectorCode,
            source.Orderables, source.CollectionDayOfMonth, source.CollectionTime.ToString("HH:mm"),
            source.PatientAgeYears, source.PatientAgeCategory.ToString(), source.Sex.ToString()));

        // 1. Record the request first, so it is traceable even if the service call fails.
        var prediction = new Prediction
        {
            SpecimenId = specimenId,
            PredictionStatus = PredictionStatus.Pending,
            InputFeaturesJson = JsonSerializer.Serialize(request, Json),
            RequestedByUserId = requestedByUserId,
            RequestedAt = clock.GetUtcNow().UtcDateTime,
        };
        db.Predictions.Add(prediction);
        await db.SaveChangesAsync(ct);

        // 2. Call the ML service and record exactly what happened.
        var result = await mlClient.PredictAsync(request, ct);
        await ApplyAsync(prediction, result, ct);
        await db.SaveChangesAsync(CancellationToken.None);

        return (await ProjectAsync(db.Predictions.Where(p => p.Id == prediction.Id), ct)).Single();
    }

    private async Task ApplyAsync(Prediction prediction, MLCallResult<MLPredictionResponse> result, CancellationToken ct)
    {
        void Fail(PredictionStatus status, string message)
        {
            prediction.PredictionStatus = status;
            prediction.ErrorMessage = message.Length > 500 ? message[..500] : message;
            prediction.PredictedRiskLevel = null;
            prediction.RiskProbability = null;
            prediction.PredictedRedrawRisk = PredictedRedrawRisk.Unknown;
            prediction.MLModelVersionId = null;
        }

        switch (result.Outcome)
        {
            case MLCallOutcome.Unavailable:
                Fail(PredictionStatus.ServiceUnavailable, result.Error ?? "ML service unavailable.");
                return;
            case MLCallOutcome.Failed:
                Fail(PredictionStatus.Failed, result.Error ?? "ML service call failed.");
                return;
        }

        var response = result.Payload!;
        if (!string.Equals(response.PredictionStatus, nameof(PredictionStatus.Completed), StringComparison.Ordinal))
        {
            Fail(PredictionStatus.Failed, $"ML service could not produce a prediction: {response.Message ?? response.PredictionStatus}");
            return;
        }

        var version = await db.MLModelVersions.AsNoTracking().SingleOrDefaultAsync(v => v.VersionLabel == response.ModelVersion, ct);
        if (version is null)
        {
            Fail(PredictionStatus.Failed, $"Model version '{response.ModelVersion}' is not registered. An administrator must sync and activate it.");
            return;
        }
        if (!version.IsActive)
        {
            Fail(PredictionStatus.Failed, $"Model version '{response.ModelVersion}' is not the active model version.");
            return;
        }
        if (!Enum.TryParse<RiskLevel>(response.RiskLevel, ignoreCase: false, out var riskLevel) || !Enum.IsDefined(riskLevel))
        {
            Fail(PredictionStatus.Failed, $"ML service returned an invalid risk level '{response.RiskLevel}'.");
            return;
        }

        prediction.PredictionStatus = PredictionStatus.Completed;
        prediction.MLModelVersionId = version.Id;
        prediction.PredictedRiskLevel = riskLevel;
        prediction.PredictedRedrawRisk =
            Enum.TryParse<PredictedRedrawRisk>(response.PredictedRedrawRisk, ignoreCase: false, out var redraw) && Enum.IsDefined(redraw)
                ? redraw
                : PredictedRedrawRisk.Unknown;
        prediction.RiskProbability =
            version.IsCalibrated && response.IsCalibrated && response.RiskProbability is >= 0 and <= 1
                ? Math.Round(response.RiskProbability.Value, 4, MidpointRounding.AwayFromZero)
                : null; // uncalibrated scores are not presented as probabilities
        prediction.CompletedAt = clock.GetUtcNow().UtcDateTime;
        prediction.ErrorMessage = null;
    }

    public async Task<PagedResult<PredictionDto>> SearchAsync(PredictionQuery query, CancellationToken ct)
    {
        var predictions = db.Predictions.AsNoTracking();
        if (query.SpecimenId is { } specimenId) predictions = predictions.Where(p => p.SpecimenId == specimenId);
        if (query.Status is { } status) predictions = predictions.Where(p => p.PredictionStatus == status);
        if (query.RiskLevel is { } risk) predictions = predictions.Where(p => p.PredictedRiskLevel == risk);
        if (query.MLModelVersionId is { } versionId) predictions = predictions.Where(p => p.MLModelVersionId == versionId);

        var total = await predictions.CountAsync(ct);
        var items = await ProjectAsync(predictions.OrderByDescending(p => p.Id).Skip(query.Skip).Take(query.PageSize), ct);
        return new PagedResult<PredictionDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<PredictionDetailDto> GetAsync(long id, CancellationToken ct)
    {
        var dto = (await ProjectAsync(db.Predictions.AsNoTracking().Where(p => p.Id == id), ct)).SingleOrDefault()
            ?? throw NotFoundException.For("Prediction", id);

        var features = await db.Predictions.Where(p => p.Id == id).Select(p => p.InputFeaturesJson).SingleAsync(ct);
        var feedback = await db.PredictionFeedback.AsNoTracking()
            .Where(f => f.PredictionId == id)
            .OrderBy(f => f.Id)
            .Select(f => new PredictionFeedbackDto(f.Id, f.SubmittedByUserId,
                db.Users.Where(u => u.Id == f.SubmittedByUserId).Select(u => u.FullName).FirstOrDefault(),
                f.WasUseful, f.Comment, f.CreatedAt))
            .ToListAsync(ct);

        return new PredictionDetailDto(dto, features, feedback);
    }

    public async Task<PredictionFeedbackDto> AddFeedbackAsync(long predictionId, CreatePredictionFeedbackRequest request, Guid userId, CancellationToken ct)
    {
        if (request.WasUseful is null && string.IsNullOrWhiteSpace(request.Comment))
            throw new RequestValidationException("Feedback", "Provide WasUseful and/or a comment.");
        if (!await db.Predictions.AnyAsync(p => p.Id == predictionId, ct))
            throw NotFoundException.For("Prediction", predictionId);

        var feedback = new PredictionFeedback
        {
            PredictionId = predictionId,
            SubmittedByUserId = userId,
            WasUseful = request.WasUseful,
            Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
        };
        db.PredictionFeedback.Add(feedback);
        await db.SaveChangesAsync(ct);

        var name = await db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(ct);
        return new PredictionFeedbackDto(feedback.Id, userId, name, feedback.WasUseful, feedback.Comment, feedback.CreatedAt);
    }

    private async Task<List<PredictionDto>> ProjectAsync(IQueryable<Prediction> predictions, CancellationToken ct)
    {
        var rows = await (
            from p in predictions
            join v in db.SpecimenHemolysisStatuses on p.SpecimenId equals v.SpecimenId
            select new
            {
                p.Id, p.SpecimenId, p.Specimen.SpecimenCode, p.PredictionStatus, p.PredictedRiskLevel, p.RiskProbability,
                p.PredictedRedrawRisk, p.MLModelVersionId,
                ModelVersion = p.MLModelVersion != null ? p.MLModelVersion.VersionLabel : null,
                p.ErrorMessage, p.RequestedByUserId,
                RequestedByName = db.Users.Where(u => u.Id == p.RequestedByUserId).Select(u => u.FullName).FirstOrDefault(),
                p.RequestedAt, p.CompletedAt, v.AnyExceeded, v.AllBelow, p.Specimen.ActualSampleStatus,
                FeedbackCount = p.Feedback.Count,
            }).ToListAsync(ct);

        return rows.Select(r => new PredictionDto(
            r.Id, r.SpecimenId, r.SpecimenCode, r.PredictionStatus, r.PredictedRiskLevel, r.RiskProbability,
            r.PredictedRedrawRisk, r.MLModelVersionId, r.ModelVersion, r.ErrorMessage, r.RequestedByUserId,
            r.RequestedByName, r.RequestedAt, r.CompletedAt, HemolysisRule.ForSpecimen(r.AnyExceeded, r.AllBelow),
            r.ActualSampleStatus, r.FeedbackCount)).ToList();
    }
}

/// <summary>Model version registry. Registration is read from the ML service; activation is an explicit admin decision.</summary>
public sealed class MLModelService(AppDbContext db, IMLPredictionClient mlClient) : IMLModelService
{
    public async Task<IReadOnlyList<MLModelVersionDto>> ListAsync(CancellationToken ct) =>
        await db.MLModelVersions.AsNoTracking()
            .OrderByDescending(v => v.TrainedAt)
            .Select(v => new MLModelVersionDto(v.Id, v.VersionLabel, v.Algorithm, v.TargetDefinition, v.FeatureSetVersion,
                v.IsCalibrated, v.MetricsJson, v.ArtifactSha256, v.TrainedAt, v.IsActive, v.Notes,
                db.Predictions.Count(p => p.MLModelVersionId == v.Id), v.CreatedAt))
            .ToListAsync(ct);

    public async Task<MLModelVersionDto> SyncFromServiceAsync(CancellationToken ct)
    {
        var result = await mlClient.GetModelInfoAsync(ct);
        if (result.Outcome != MLCallOutcome.Success)
            throw new DomainRuleException($"Could not read model information from the ML service: {result.Error}");

        var info = result.Payload!;
        var existing = await db.MLModelVersions.SingleOrDefaultAsync(v => v.VersionLabel == info.ModelVersion, ct);
        if (existing is not null)
        {
            if (!string.Equals(existing.ArtifactSha256, info.ArtifactSha256, StringComparison.OrdinalIgnoreCase))
                throw new ConflictException(
                    $"Model version '{info.ModelVersion}' is already registered with a different artifact hash. Version labels must not be reused.");
            return await GetAsync(existing.Id, ct);
        }

        var version = new MLModelVersion
        {
            VersionLabel = info.ModelVersion,
            Algorithm = info.Algorithm,
            TargetDefinition = info.TargetDefinition,
            FeatureSetVersion = info.FeatureSetVersion,
            IsCalibrated = info.IsCalibrated,
            MetricsJson = info.Metrics.GetRawText(),
            ArtifactSha256 = info.ArtifactSha256.ToLowerInvariant(),
            TrainedAt = info.TrainedAt.ToUniversalTime(),
            IsActive = false, // activation is a separate, explicit decision
            Notes = info.Notes is { Length: > 1000 } notes ? notes[..1000] : info.Notes,
        };
        db.MLModelVersions.Add(version);
        await db.SaveChangesAsync(ct);
        return await GetAsync(version.Id, ct);
    }

    public async Task<MLModelVersionDto> ActivateAsync(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var target = await db.MLModelVersions.FindAsync([id], ct) ?? throw NotFoundException.For("Model version", id);

        // Deactivate first (separate save) so the "only one active" unique index is never violated.
        var active = await db.MLModelVersions.Where(v => v.IsActive && v.Id != id).ToListAsync(ct);
        foreach (var version in active) version.IsActive = false;
        await db.SaveChangesAsync(ct);

        target.IsActive = true;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<MLModelVersionDto> DeactivateAsync(int id, CancellationToken ct)
    {
        var version = await db.MLModelVersions.FindAsync([id], ct) ?? throw NotFoundException.For("Model version", id);
        version.IsActive = false;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private async Task<MLModelVersionDto> GetAsync(int id, CancellationToken ct) =>
        (await ListAsync(ct)).Single(v => v.Id == id);
}
