using System.Data;
using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Thresholds;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Services;

/// <summary>
/// Effective-dated HI redraw thresholds. A change creates a new version and closes the current one;
/// existing versions are never edited or deleted, so past evaluations remain explainable.
/// </summary>
public sealed class ThresholdService(AppDbContext db) : IThresholdService
{
    public async Task<IReadOnlyList<ThresholdDto>> ListAsync(int? orderableId, CancellationToken ct) =>
        await db.HemolysisThresholds.AsNoTracking()
            .Where(t => orderableId == null || t.OrderableId == orderableId)
            .OrderBy(t => t.Orderable.Name).ThenBy(t => t.EffectiveFrom)
            .Select(t => new ThresholdDto(t.Id, t.OrderableId, t.Orderable.Name, t.ThresholdValue,
                t.EffectiveFrom, t.EffectiveTo, t.EffectiveFrom == null, t.Notes))
            .ToListAsync(ct);

    public async Task<ThresholdDto?> GetInEffectAsync(int orderableId, DateOnly date, CancellationToken ct)
    {
        if (!await db.Orderables.AnyAsync(o => o.Id == orderableId, ct))
        {
            throw NotFoundException.For("Orderable", orderableId);
        }

        return await db.HemolysisThresholds.AsNoTracking()
            .Where(t => t.OrderableId == orderableId
                        && (t.EffectiveFrom == null || t.EffectiveFrom <= date)
                        && (t.EffectiveTo == null || date < t.EffectiveTo))
            .OrderByDescending(t => t.EffectiveFrom)
            .Select(t => new ThresholdDto(t.Id, t.OrderableId, t.Orderable.Name, t.ThresholdValue,
                t.EffectiveFrom, t.EffectiveTo, t.EffectiveFrom == null, t.Notes))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ThresholdDto> CreateVersionAsync(CreateThresholdRequest request, Guid userId, CancellationToken ct)
    {
        var orderableId = request.OrderableId!.Value;
        var effectiveFrom = request.EffectiveFrom!.Value;

        // Serializable: two administrators cannot create overlapping versions at the same time.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var orderable = await db.Orderables.FindAsync([orderableId], ct)
            ?? throw NotFoundException.For("Orderable", orderableId);
        if (!orderable.IsActive)
        {
            throw new DomainRuleException($"Orderable '{orderable.Name}' is inactive.");
        }

        var history = await db.HemolysisThresholds.Where(t => t.OrderableId == orderableId).ToListAsync(ct);
        EffectivePeriod.CloseCurrentForNewVersion(history, effectiveFrom);

        var version = new HemolysisThreshold
        {
            OrderableId = orderableId,
            ThresholdValue = request.ThresholdValue!.Value,
            EffectiveFrom = effectiveFrom,
            Notes = request.Notes?.Trim(),
            CreatedByUserId = userId,
        };
        db.HemolysisThresholds.Add(version);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new ThresholdDto(version.Id, orderableId, orderable.Name, version.ThresholdValue,
            version.EffectiveFrom, version.EffectiveTo, false, version.Notes);
    }
}

/// <summary>Effective-dated redraw costs per encounter type (same versioning rules as thresholds).</summary>
public sealed class RedrawCostService(AppDbContext db) : IRedrawCostService
{
    public async Task<IReadOnlyList<RedrawCostDto>> ListAsync(int? encounterTypeId, CancellationToken ct) =>
        await db.RedrawCosts.AsNoTracking()
            .Where(c => encounterTypeId == null || c.EncounterTypeId == encounterTypeId)
            .OrderBy(c => c.EncounterType.Name).ThenBy(c => c.EffectiveFrom)
            .Select(c => new RedrawCostDto(c.Id, c.EncounterTypeId, c.EncounterType.Name, c.Cost,
                c.EffectiveFrom, c.EffectiveTo, c.EffectiveFrom == null))
            .ToListAsync(ct);

    public async Task<RedrawCostDto?> GetInEffectAsync(int encounterTypeId, DateOnly date, CancellationToken ct)
    {
        if (!await db.EncounterTypes.AnyAsync(e => e.Id == encounterTypeId, ct))
        {
            throw NotFoundException.For("EncounterType", encounterTypeId);
        }

        return await db.RedrawCosts.AsNoTracking()
            .Where(c => c.EncounterTypeId == encounterTypeId
                        && (c.EffectiveFrom == null || c.EffectiveFrom <= date)
                        && (c.EffectiveTo == null || date < c.EffectiveTo))
            .OrderByDescending(c => c.EffectiveFrom)
            .Select(c => new RedrawCostDto(c.Id, c.EncounterTypeId, c.EncounterType.Name, c.Cost,
                c.EffectiveFrom, c.EffectiveTo, c.EffectiveFrom == null))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<RedrawCostDto> CreateVersionAsync(CreateRedrawCostRequest request, CancellationToken ct)
    {
        var encounterTypeId = request.EncounterTypeId!.Value;
        var effectiveFrom = request.EffectiveFrom!.Value;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var encounterType = await db.EncounterTypes.FindAsync([encounterTypeId], ct)
            ?? throw NotFoundException.For("EncounterType", encounterTypeId);
        if (!encounterType.IsActive)
        {
            throw new DomainRuleException($"Encounter type '{encounterType.Name}' is inactive.");
        }

        var history = await db.RedrawCosts.Where(c => c.EncounterTypeId == encounterTypeId).ToListAsync(ct);
        EffectivePeriod.CloseCurrentForNewVersion(history, effectiveFrom);

        var version = new RedrawCost
        {
            EncounterTypeId = encounterTypeId,
            Cost = request.Cost!.Value,
            EffectiveFrom = effectiveFrom,
        };
        db.RedrawCosts.Add(version);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new RedrawCostDto(version.Id, encounterTypeId, encounterType.Name, version.Cost,
            version.EffectiveFrom, version.EffectiveTo, false);
    }
}
