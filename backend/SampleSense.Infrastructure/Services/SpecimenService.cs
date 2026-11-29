using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Specimen;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Services;

public sealed class SpecimenService(AppDbContext db, TimeProvider clock) : ISpecimenService
{
    private const HemolysisBasedStatus Exceeded = HemolysisBasedStatus.ThresholdExceeded;
    private const HemolysisBasedStatus Below = HemolysisBasedStatus.BelowThreshold;

    public async Task<PagedResult<SpecimenSummaryDto>> SearchAsync(SpecimenQuery query, CancellationToken ct)
    {
        var specimens = db.Specimens.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            specimens = specimens.Where(s => s.SpecimenCode.StartsWith(term) || s.Patient.PatientCode.StartsWith(term));
        }
        if (query.EncounterTypeId is { } encounterTypeId) specimens = specimens.Where(s => s.EncounterTypeId == encounterTypeId);
        if (query.NursingUnitId is { } nursingUnitId) specimens = specimens.Where(s => s.NursingUnitId == nursingUnitId);
        if (query.CollectorId is { } collectorId) specimens = specimens.Where(s => s.CollectorId == collectorId);
        if (query.PatientId is { } patientId) specimens = specimens.Where(s => s.PatientId == patientId);
        if (query.ActualStatus is { } actual) specimens = specimens.Where(s => s.ActualSampleStatus == actual);
        if (query.HasSourceDataConflict is { } conflict) specimens = specimens.Where(s => s.HasSourceDataConflict == conflict);

        if (query.AwaitingOutcome is { } awaiting)
        {
            specimens = awaiting
                ? specimens.Where(s => s.ActualSampleStatus == null || s.ActualSampleStatus == ActualSampleStatus.Pending)
                : specimens.Where(s => s.ActualSampleStatus != null && s.ActualSampleStatus != ActualSampleStatus.Pending);
        }

        // Specimen-level rule-derived status (same rule as HemolysisRule.ForSpecimen), evaluated in SQL.
        specimens = query.HemolysisStatus switch
        {
            Exceeded => specimens.Where(s => s.Orders.Any(o => o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Exceeded)),
            Below => specimens.Where(s => s.Orders.Any() &&
                s.Orders.All(o => o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Below)),
            HemolysisBasedStatus.Unknown => specimens.Where(s =>
                !s.Orders.Any(o => o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Exceeded) &&
                !(s.Orders.Any() && s.Orders.All(o => o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Below))),
            _ => specimens,
        };

        var total = await specimens.CountAsync(ct);
        var rows = await specimens
            .OrderByDescending(s => s.Id)
            .Skip(query.Skip).Take(query.PageSize)
            .Select(s => new
            {
                s.Id,
                s.SpecimenCode,
                PatientCode = s.Patient.PatientCode,
                EncounterType = s.EncounterType.Name,
                NursingUnit = s.NursingUnit.Code,
                CollectorCode = s.Collector != null ? s.Collector.Code : null,
                s.CollectionDate,
                s.CollectionDayOfMonth,
                s.CollectionTime,
                OrderCount = s.Orders.Count,
                AnyExceeded = s.Orders.Any(o => o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Exceeded),
                AllBelow = s.Orders.Any() &&
                           s.Orders.All(o => o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Below),
                s.ActualSampleStatus,
                s.HasSourceDataConflict,
                IsImported = s.DatasetImportId != null,
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new SpecimenSummaryDto(
            r.Id, r.SpecimenCode, r.PatientCode, r.EncounterType, r.NursingUnit, r.CollectorCode, r.CollectionDate,
            r.CollectionDayOfMonth, r.CollectionTime, r.OrderCount, HemolysisRule.ForSpecimen(r.AnyExceeded, r.AllBelow),
            r.ActualSampleStatus, r.HasSourceDataConflict, r.IsImported)).ToList();

        return new PagedResult<SpecimenSummaryDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<SpecimenDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var s = await db.Specimens.AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.SpecimenType)
            .Include(x => x.DrawSite)
            .Include(x => x.NursingUnit)
            .Include(x => x.EncounterType)
            .Include(x => x.MedicalService)
            .Include(x => x.Collector)
            .Include(x => x.Orders).ThenInclude(o => o.Orderable)
            .Include(x => x.Orders).ThenInclude(o => o.HemolysisResult)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw NotFoundException.For("Specimen", id);

        var verifiedByName = s.ActualStatusVerifiedByUserId is { } userId
            ? await db.Users.Where(u => u.Id == userId).Select(u => u.FullName).SingleOrDefaultAsync(ct)
            : null;

        var orders = s.Orders.OrderBy(o => o.Id).Select(o => new SpecimenOrderDto(
            o.Id, o.OrderCode, o.OrderableId, o.Orderable.Name, o.HasSourceDataConflict,
            o.HemolysisResult is null ? null : ToDto(o.HemolysisResult))).ToList();

        var specimenStatus = HemolysisRule.ForSpecimen(
            s.Orders.Select(o => o.HemolysisResult?.HemolysisBasedStatus).ToList());

        return new SpecimenDetailDto(
            s.Id, s.SpecimenCode, s.PatientId, s.Patient.PatientCode, s.Patient.Sex, s.PatientAgeYears,
            s.PatientAgeCategory, s.SpecimenType.Code, s.DrawSite?.Name, s.NursingUnit.Code, s.EncounterType.Name,
            s.MedicalService.Name, s.CollectorId, s.Collector?.Code, s.CollectionDate, s.CollectionDayOfMonth,
            s.CollectionTime, specimenStatus, HemolysisResultDto.RuleDerivedBasis,
            new ActualOutcomeDto(s.ActualSampleStatus, s.ActualStatusReason, s.ActualStatusVerifiedByUserId,
                verifiedByName, s.ActualStatusVerifiedAt),
            s.HasSourceDataConflict, s.DatasetImportId, orders, s.CreatedAt);
    }

    public async Task<SpecimenDetailDto> CreateAsync(CreateSpecimenRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        var category = request.PatientAgeCategory!.Value;
        if (category == AgeCategory.Exact && request.PatientAgeYears is null)
            errors["PatientAgeYears"] = ["PatientAgeYears is required when PatientAgeCategory is Exact."];
        if (category != AgeCategory.Exact && request.PatientAgeYears is not null)
            errors["PatientAgeYears"] = ["PatientAgeYears must be empty unless PatientAgeCategory is Exact."];
        if (request.CollectionDate > today.AddDays(1)) // one day of tolerance for time zones
            errors["CollectionDate"] = ["CollectionDate cannot be in the future."];

        var orderCodes = request.Orders.Select(o => o.OrderCode.Trim()).ToList();
        if (orderCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count() != orderCodes.Count)
            errors["Orders"] = ["Order codes must be unique within the specimen."];

        // Referenced records must exist and be active.
        await RequireAsync(db.Patients.AnyAsync(p => p.Id == request.PatientId, ct), "PatientId", "Patient not found.", errors);
        await RequireActiveAsync<SpecimenType>(request.SpecimenTypeId, "SpecimenTypeId", errors, ct);
        await RequireActiveAsync<NursingUnit>(request.NursingUnitId, "NursingUnitId", errors, ct);
        await RequireActiveAsync<EncounterType>(request.EncounterTypeId, "EncounterTypeId", errors, ct);
        await RequireActiveAsync<MedicalService>(request.MedicalServiceId, "MedicalServiceId", errors, ct);
        if (request.DrawSiteId is not null) await RequireActiveAsync<DrawSite>(request.DrawSiteId, "DrawSiteId", errors, ct);
        if (request.CollectorId is { } collectorId)
            await RequireAsync(db.Collectors.AnyAsync(c => c.Id == collectorId && c.IsActive, ct),
                "CollectorId", "Collector not found or inactive.", errors);

        var orderableIds = request.Orders.Select(o => o.OrderableId!.Value).Distinct().ToList();
        var activeOrderables = await db.Orderables.CountAsync(o => orderableIds.Contains(o.Id) && o.IsActive, ct);
        if (activeOrderables != orderableIds.Count)
            errors["Orders"] = [.. errors.GetValueOrDefault("Orders", []), "One or more orderables do not exist or are inactive."];

        if (errors.Count > 0) throw new RequestValidationException(errors);

        var specimenCode = request.SpecimenCode.Trim();
        if (await db.Specimens.AnyAsync(s => s.SpecimenCode == specimenCode, ct))
            throw new ConflictException($"Specimen code '{specimenCode}' already exists.");
        var existingOrders = await db.SpecimenOrders.Where(o => orderCodes.Contains(o.OrderCode)).Select(o => o.OrderCode).ToListAsync(ct);
        if (existingOrders.Count > 0)
            throw new ConflictException($"Order code(s) already exist: {string.Join(", ", existingOrders)}.");

        var specimen = new Specimen
        {
            SpecimenCode = specimenCode,
            PatientId = request.PatientId!.Value,
            CollectorId = request.CollectorId,
            SpecimenTypeId = request.SpecimenTypeId!.Value,
            DrawSiteId = request.DrawSiteId,
            NursingUnitId = request.NursingUnitId!.Value,
            EncounterTypeId = request.EncounterTypeId!.Value,
            MedicalServiceId = request.MedicalServiceId!.Value,
            PatientAgeYears = request.PatientAgeYears is int years ? (byte)years : null,
            PatientAgeCategory = category,
            CollectionDate = request.CollectionDate,
            CollectionDayOfMonth = (byte)request.CollectionDate!.Value.Day,
            CollectionTime = request.CollectionTime!.Value,
            ActualSampleStatus = null,
        };
        foreach (var order in request.Orders)
        {
            specimen.Orders.Add(new SpecimenOrder { OrderCode = order.OrderCode.Trim(), OrderableId = order.OrderableId!.Value });
        }

        db.Specimens.Add(specimen);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new ConflictException("The specimen or one of its order codes was created by another request.");
        }

        return await GetAsync(specimen.Id, ct);
    }

    public async Task<SpecimenDetailDto> SetActualOutcomeAsync(
        int id, SetActualOutcomeRequest request, Guid verifiedByUserId, CancellationToken ct)
    {
        var status = request.Status!.Value;
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        if (status == ActualSampleStatus.Rejected && reason is null)
            throw new RequestValidationException("Reason", "A reason is required when a specimen is rejected.");

        var specimen = await db.Specimens.FindAsync([id], ct) ?? throw NotFoundException.For("Specimen", id);

        specimen.ActualSampleStatus = status;
        specimen.ActualStatusReason = reason;
        specimen.ActualStatusVerifiedByUserId = verifiedByUserId;
        specimen.ActualStatusVerifiedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);

        return await GetAsync(id, ct);
    }

    internal static HemolysisResultDto ToDto(HemolysisResult r) => new(
        r.Id, r.HemolysisIndex, r.AppliedThresholdValue, r.HemolysisBasedStatus, r.StatusRule,
        HemolysisResultDto.RuleDerivedBasis, r.ResultSource, r.CreatedAt);

    private async Task RequireActiveAsync<T>(int? id, string field, Dictionary<string, string[]> errors, CancellationToken ct)
        where T : class, ILookupEntity =>
        await RequireAsync(db.Set<T>().AnyAsync(e => e.Id == id && e.IsActive, ct), field, $"{field}: not found or inactive.", errors);

    private static async Task RequireAsync(Task<bool> check, string field, string message, Dictionary<string, string[]> errors)
    {
        if (!await check) errors[field] = [message];
    }
}

/// <summary>Records post-collection HI results and derives the rule-based status with the threshold in effect.</summary>
public sealed class HemolysisService(AppDbContext db) : IHemolysisService
{
    public async Task<PagedResult<HemolysisResultRowDto>> SearchAsync(HemolysisResultQuery query, CancellationToken ct)
    {
        var results = db.HemolysisResults.AsNoTracking();
        if (query.Status is { } status) results = results.Where(r => r.HemolysisBasedStatus == status);
        if (query.OrderableId is { } orderableId) results = results.Where(r => r.SpecimenOrder.OrderableId == orderableId);
        if (query.EncounterTypeId is { } encounterTypeId) results = results.Where(r => r.SpecimenOrder.Specimen.EncounterTypeId == encounterTypeId);
        if (query.Source is { } source) results = results.Where(r => r.ResultSource == source);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            results = results.Where(r => r.SpecimenOrder.OrderCode.StartsWith(term) || r.SpecimenOrder.Specimen.SpecimenCode.StartsWith(term));
        }

        var total = await results.CountAsync(ct);
        var items = await results.OrderByDescending(r => r.Id)
            .Skip(query.Skip).Take(query.PageSize)
            .Select(r => new HemolysisResultRowDto(
                r.Id, r.SpecimenOrderId, r.SpecimenOrder.OrderCode, r.SpecimenOrder.SpecimenId, r.SpecimenOrder.Specimen.SpecimenCode,
                r.SpecimenOrder.Orderable.Name, r.SpecimenOrder.Specimen.EncounterType.Name, r.HemolysisIndex,
                r.AppliedThresholdValue, r.HemolysisBasedStatus, r.ResultSource, r.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<HemolysisResultRowDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<HemolysisResultDto> RecordResultAsync(int specimenOrderId, decimal hemolysisIndex, Guid enteredByUserId, CancellationToken ct)
    {
        var order = await db.SpecimenOrders
            .Include(o => o.Specimen)
            .Include(o => o.HemolysisResult)
            .SingleOrDefaultAsync(o => o.Id == specimenOrderId, ct)
            ?? throw NotFoundException.For("Specimen order", specimenOrderId);

        if (order.HemolysisResult is not null)
            throw new ConflictException("A hemolysis result is already recorded for this order. Results are not overwritten.");

        // Threshold in effect on the collection date. Imported specimens have no date: their baseline applies.
        var date = order.Specimen.CollectionDate;
        var thresholds = db.HemolysisThresholds.AsNoTracking().Where(t => t.OrderableId == order.OrderableId);
        thresholds = date is { } d
            ? thresholds.Where(t => (t.EffectiveFrom == null || t.EffectiveFrom <= d) && (t.EffectiveTo == null || d < t.EffectiveTo))
            : thresholds.Where(t => t.EffectiveFrom == null);
        var threshold = await thresholds.OrderByDescending(t => t.EffectiveFrom).FirstOrDefaultAsync(ct);

        var result = new HemolysisResult
        {
            SpecimenOrderId = order.Id,
            HemolysisIndex = hemolysisIndex,
            HemolysisThresholdId = threshold?.Id,
            AppliedThresholdValue = threshold?.ThresholdValue,
            HemolysisBasedStatus = HemolysisRule.Evaluate(hemolysisIndex, threshold?.ThresholdValue),
            StatusRule = HemolysisRule.Description,
            ResultSource = ResultSource.Manual,
            EnteredByUserId = enteredByUserId,
        };
        db.HemolysisResults.Add(result);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new ConflictException("A hemolysis result was recorded for this order by another request.");
        }

        return SpecimenService.ToDto(result);
    }
}
