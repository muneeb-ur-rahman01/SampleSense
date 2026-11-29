using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Reports;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Persistence;
using SampleSense.Infrastructure.Persistence.ReadModels;

namespace SampleSense.Infrastructure.Services;

/// <summary>
/// Dashboard, reports and collector analytics. All hemolysis figures are RULE-DERIVED (HI >= threshold);
/// verified outcomes are reported separately and never inferred.
/// </summary>
public sealed class ReportService(AppDbContext db, TimeProvider clock) : IReportService
{
    private const HemolysisBasedStatus Exceeded = HemolysisBasedStatus.ThresholdExceeded;
    private const HemolysisBasedStatus Below = HemolysisBasedStatus.BelowThreshold;
    private const string RuleBasis = "Rule-derived: HI >= orderable threshold. Not a laboratory rejection decision.";

    // Flat row shapes that EF Core can group and count in SQL.
    private sealed class Row { public string Group { get; init; } = ""; public bool Exceeded { get; init; } public bool Below { get; init; } }
    private sealed class KeyRow { public int Key { get; init; } public bool Exceeded { get; init; } public bool Below { get; init; } public bool Rejected { get; init; } }

    // ---------------------------------------------------------------------------------------- Dashboard
    public async Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct)
    {
        var patients = await db.Patients.CountAsync(ct);
        var specimens = await db.Specimens.CountAsync(ct);
        var orders = await db.SpecimenOrders.CountAsync(ct);
        var conflicts = await db.Specimens.CountAsync(s => s.HasSourceDataConflict, ct);

        var specimenStatus = Counts(await GroupAsync(SpecimenRows(db.Specimens, s => "All"), ct)).FirstOrDefault()?.Counts
            ?? new StatusCountsDto(0, 0, 0, 0);

        var orderStatusRaw = await db.HemolysisResults.GroupBy(r => r.HemolysisBasedStatus)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        int OrderCount(HemolysisBasedStatus s) => orderStatusRaw.FirstOrDefault(x => x.Key == s)?.Count ?? 0;
        var orderStatus = new StatusCountsDto(orders, OrderCount(Exceeded), OrderCount(Below),
            orders - OrderCount(Exceeded) - OrderCount(Below)); // orders without a result are Unknown

        var outcomesRaw = await db.Specimens.GroupBy(s => s.ActualSampleStatus)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        int Outcome(ActualSampleStatus? s) => outcomesRaw.FirstOrDefault(x => x.Key == s)?.Count ?? 0;
        var outcomes = new OutcomeCountsDto(Outcome(ActualSampleStatus.Accepted), Outcome(ActualSampleStatus.Rejected),
            Outcome(ActualSampleStatus.Pending), Outcome(ActualSampleStatus.NotApplicable), Outcome(null));

        var predictionsByStatus = (await db.Predictions.GroupBy(p => p.PredictionStatus)
                .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
            .Select(x => new NamedCountDto(x.Key.ToString(), x.Count)).ToList();
        var predictionsByRisk = (await db.Predictions
                .Where(p => p.PredictionStatus == PredictionStatus.Completed && p.PredictedRiskLevel != null)
                .GroupBy(p => p.PredictedRiskLevel).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
            .Select(x => new NamedCountDto(x.Key!.Value.ToString(), x.Count)).ToList();

        var activeModel = await db.MLModelVersions.Where(v => v.IsActive).Select(v => v.VersionLabel).FirstOrDefaultAsync(ct);
        var lastImport = await db.DatasetImports.Where(i => i.Status == ImportStatus.Completed)
            .MaxAsync(i => (DateTime?)i.CompletedAt, ct);

        var byEncounter = Counts(await GroupAsync(SpecimenRows(db.Specimens, s => s.EncounterType.Name), ct));
        var topOrderables = Counts(await GroupAsync(OrderRows(db.SpecimenOrders), ct))
            .OrderByDescending(r => r.Counts.ThresholdExceeded).ThenBy(r => r.Group).Take(10).ToList();

        var byDay = await (
                from s in db.Specimens
                join v in db.SpecimenHemolysisStatuses on s.Id equals v.SpecimenId
                group v by s.CollectionDayOfMonth into g
                select new { Day = g.Key, Total = g.Count(), Exceeded = g.Count(x => x.AnyExceeded) })
            .OrderBy(x => x.Day).ToListAsync(ct);

        return new DashboardSummaryDto(
            patients, specimens, orders, conflicts, specimenStatus, orderStatus, outcomes,
            predictionsByStatus, predictionsByRisk, activeModel, lastImport,
            byEncounter, topOrderables, byDay.Select(d => new DayTrendDto(d.Day, d.Total, d.Exceeded)).ToList());
    }

    // ---------------------------------------------------------------------------------------- Hemolysis report
    public async Task<HemolysisReportDto> GetHemolysisReportAsync(HemolysisReportQuery query, CancellationToken ct)
    {
        var specimens = db.Specimens.AsQueryable();
        if (query.EncounterTypeId is { } encounterTypeId) specimens = specimens.Where(s => s.EncounterTypeId == encounterTypeId);
        if (query.NursingUnitId is { } nursingUnitId) specimens = specimens.Where(s => s.NursingUnitId == nursingUnitId);

        if (query.GroupBy == HemolysisReportGrouping.Orderable)
        {
            var orders = db.SpecimenOrders.Where(o => specimens.Any(s => s.Id == o.SpecimenId));
            var orderRows = Counts(await GroupAsync(OrderRows(orders), ct)).OrderBy(r => r.Group).ToList();
            return new HemolysisReportDto(query.GroupBy, "Order", RuleBasis, orderRows);
        }

        var rows = query.GroupBy switch
        {
            HemolysisReportGrouping.EncounterType => SpecimenRows(specimens, s => s.EncounterType.Name),
            HemolysisReportGrouping.NursingUnit => SpecimenRows(specimens, s => s.NursingUnit.Code),
            HemolysisReportGrouping.MedicalService => SpecimenRows(specimens, s => s.MedicalService.Name),
            HemolysisReportGrouping.SpecimenType => SpecimenRows(specimens, s => s.SpecimenType.Code),
            _ => throw new RequestValidationException("GroupBy", "Unsupported grouping."),
        };
        var result = Counts(await GroupAsync(rows, ct)).OrderBy(r => r.Group).ToList();
        return new HemolysisReportDto(query.GroupBy, "Specimen", RuleBasis, result);
    }

    // ---------------------------------------------------------------------------------------- Redraw / cost
    public async Task<RedrawCostReportDto> GetRedrawCostReportAsync(CancellationToken ct)
    {
        var grouped = await GroupByKeyAsync(KeyRows(db.Specimens, s => s.EncounterTypeId), ct);
        var names = await db.EncounterTypes.ToDictionaryAsync(e => e.Id, e => e.Name, ct);

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var costs = (await db.RedrawCosts.AsNoTracking()
                .Where(c => (c.EffectiveFrom == null || c.EffectiveFrom <= today) && (c.EffectiveTo == null || today < c.EffectiveTo))
                .ToListAsync(ct))
            .GroupBy(c => c.EncounterTypeId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.EffectiveFrom).First().Cost);

        var rows = grouped.Select(g =>
        {
            decimal? cost = costs.TryGetValue(g.Key, out var c) ? c : null;
            return new RedrawCostRowDto(names.GetValueOrDefault(g.Key, $"#{g.Key}"), g.Total, g.Exceeded, g.Rejected,
                cost, cost * g.Exceeded, cost * g.Rejected);
        }).OrderBy(r => r.EncounterType).ToList();

        return new RedrawCostReportDto(rows,
            "Estimated costs multiply RULE-DERIVED threshold exceedances (not confirmed redraws) by the redraw cost currently " +
            "in effect. Verified figures use only laboratory-verified rejections. The source does not state a currency.");
    }

    // ---------------------------------------------------------------------------------------- Collectors
    public async Task<CollectorAnalyticsDto> GetCollectorAnalyticsAsync(CollectorAnalyticsQuery query, CancellationToken ct)
    {
        var stats = await AllCollectorStatsAsync(ct);
        var overall = await OverallRateAsync(ct);

        IEnumerable<CollectorStatsDto> filtered = stats.Where(s => s.Specimens >= query.MinSpecimens);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            filtered = filtered.Where(s => s.Code.StartsWith(term, StringComparison.OrdinalIgnoreCase) ||
                                           (s.DisplayName?.StartsWith(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        filtered = string.Equals(query.SortBy, "specimens", StringComparison.OrdinalIgnoreCase)
            ? filtered.OrderByDescending(s => s.Specimens).ThenBy(s => s.Code)
            : filtered.OrderByDescending(s => s.RateLower95 ?? -1).ThenByDescending(s => s.Specimens);

        var list = filtered.ToList();
        var page = new PagedResult<CollectorStatsDto>(list.Skip(query.Skip).Take(query.PageSize).ToList(), query.Page, query.PageSize, list.Count);

        return new CollectorAnalyticsDto(page, overall, query.MinSpecimens,
            "Rule-derived exceedance rates. Ranked by the lower bound of the 95% Wilson interval so that collectors with " +
            "few specimens are not unfairly ranked. Use as a prompt for review and training, not as a performance verdict.");
    }

    public async Task<CollectorDetailDto> GetCollectorDetailAsync(int collectorId, CancellationToken ct)
    {
        if (!await db.Collectors.AnyAsync(c => c.Id == collectorId, ct)) throw NotFoundException.For("Collector", collectorId);

        var stats = (await AllCollectorStatsAsync(ct, collectorId)).SingleOrDefault()
            ?? await db.Collectors.Where(c => c.Id == collectorId)
                .Select(c => new CollectorStatsDto(c.Id, c.Code, c.DisplayName, 0, 0, 0, null, null, null)).SingleAsync(ct);

        var specimens = db.Specimens.Where(s => s.CollectorId == collectorId);
        var byEncounter = Counts(await GroupAsync(SpecimenRows(specimens, s => s.EncounterType.Name), ct)).OrderBy(r => r.Group).ToList();
        var byOrderable = Counts(await GroupAsync(OrderRows(db.SpecimenOrders.Where(o => o.Specimen.CollectorId == collectorId)), ct))
            .OrderByDescending(r => r.Counts.Total).ToList();

        return new CollectorDetailDto(stats, byEncounter, byOrderable, await OverallRateAsync(ct));
    }

    private async Task<List<CollectorStatsDto>> AllCollectorStatsAsync(CancellationToken ct, int? onlyCollectorId = null)
    {
        var specimens = db.Specimens.Where(s => s.CollectorId != null);
        if (onlyCollectorId is { } id) specimens = specimens.Where(s => s.CollectorId == id);

        var grouped = await GroupByKeyAsync(KeyRows(specimens, s => s.CollectorId!.Value), ct);
        var collectors = await db.Collectors.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);

        return grouped.Select(g =>
        {
            var collector = collectors[g.Key];
            var (rate, lower, upper) = Wilson(g.Exceeded, g.Exceeded + g.Below);
            return new CollectorStatsDto(g.Key, collector.Code, collector.DisplayName, g.Total, g.Exceeded, g.Below, rate, lower, upper);
        }).ToList();
    }

    private async Task<double?> OverallRateAsync(CancellationToken ct) =>
        (await GroupAsync(SpecimenRows(db.Specimens, s => "All"), ct)).Select(g => ToCounts(g).ExceededRate).FirstOrDefault();

    /// <summary>95% Wilson score interval for a binomial proportion.</summary>
    internal static (double? Rate, double? Lower, double? Upper) Wilson(int successes, int n)
    {
        if (n == 0) return (null, null, null);
        const double z = 1.959963984540054;
        var p = (double)successes / n;
        var denominator = 1 + z * z / n;
        var centre = (p + z * z / (2 * n)) / denominator;
        var half = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / denominator;
        return (p, Math.Max(0, centre - half), Math.Min(1, centre + half));
    }

    // ---------------------------------------------------------------------------------------- Query helpers
    /// <summary>
    /// Joins specimens with the status view and projects (group, exceeded, below), building
    /// (s, v) => new Row { Group = group(s), Exceeded = v.AnyExceeded, Below = !v.AnyExceeded &amp;&amp; v.AllBelow }
    /// as an expression so the grouping key stays translatable to SQL.
    /// </summary>
    private IQueryable<Row> SpecimenRows(IQueryable<Specimen> specimens, Expression<Func<Specimen, string>> group)
    {
        var v = Expression.Parameter(typeof(SpecimenHemolysisStatusView), "v");
        var anyExceeded = Expression.Property(v, nameof(SpecimenHemolysisStatusView.AnyExceeded));
        var body = Expression.MemberInit(Expression.New(typeof(Row)),
            Expression.Bind(typeof(Row).GetProperty(nameof(Row.Group))!, group.Body),
            Expression.Bind(typeof(Row).GetProperty(nameof(Row.Exceeded))!, anyExceeded),
            Expression.Bind(typeof(Row).GetProperty(nameof(Row.Below))!,
                Expression.AndAlso(Expression.Not(anyExceeded), Expression.Property(v, nameof(SpecimenHemolysisStatusView.AllBelow)))));
        var selector = Expression.Lambda<Func<Specimen, SpecimenHemolysisStatusView, Row>>(body, group.Parameters[0], v);

        return specimens.Join(db.SpecimenHemolysisStatuses, s => s.Id, x => x.SpecimenId, selector);
    }

    private IQueryable<Row> OrderRows(IQueryable<SpecimenOrder> orders) =>
        orders.Select(o => new Row
        {
            Group = o.Orderable.Name,
            Exceeded = o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Exceeded,
            Below = o.HemolysisResult != null && o.HemolysisResult.HemolysisBasedStatus == Below,
        });

    /// <summary>Same as SpecimenRows with an integer key, plus whether the specimen has a VERIFIED rejection.</summary>
    private IQueryable<KeyRow> KeyRows(IQueryable<Specimen> specimens, Expression<Func<Specimen, int>> key)
    {
        var s = key.Parameters[0];
        var v = Expression.Parameter(typeof(SpecimenHemolysisStatusView), "v");
        var anyExceeded = Expression.Property(v, nameof(SpecimenHemolysisStatusView.AnyExceeded));
        var rejected = Expression.Equal(
            Expression.Property(s, nameof(Specimen.ActualSampleStatus)),
            Expression.Constant(ActualSampleStatus.Rejected, typeof(ActualSampleStatus?)));
        var body = Expression.MemberInit(Expression.New(typeof(KeyRow)),
            Expression.Bind(typeof(KeyRow).GetProperty(nameof(KeyRow.Key))!, key.Body),
            Expression.Bind(typeof(KeyRow).GetProperty(nameof(KeyRow.Exceeded))!, anyExceeded),
            Expression.Bind(typeof(KeyRow).GetProperty(nameof(KeyRow.Below))!,
                Expression.AndAlso(Expression.Not(anyExceeded), Expression.Property(v, nameof(SpecimenHemolysisStatusView.AllBelow)))),
            Expression.Bind(typeof(KeyRow).GetProperty(nameof(KeyRow.Rejected))!, rejected));
        var selector = Expression.Lambda<Func<Specimen, SpecimenHemolysisStatusView, KeyRow>>(body, s, v);

        return specimens.Join(db.SpecimenHemolysisStatuses, x => x.Id, x => x.SpecimenId, selector);
    }

    private static async Task<List<(string Group, int Total, int Exceeded, int Below)>> GroupAsync(IQueryable<Row> rows, CancellationToken ct) =>
        (await rows.GroupBy(r => r.Group)
            .Select(g => new { g.Key, Total = g.Count(), Exceeded = g.Count(r => r.Exceeded), Below = g.Count(r => r.Below) })
            .ToListAsync(ct))
        .Select(x => (x.Key, x.Total, x.Exceeded, x.Below)).ToList();

    private static async Task<List<(int Key, int Total, int Exceeded, int Below, int Rejected)>> GroupByKeyAsync(IQueryable<KeyRow> rows, CancellationToken ct) =>
        (await rows.GroupBy(r => r.Key)
            .Select(g => new { g.Key, Total = g.Count(), Exceeded = g.Count(r => r.Exceeded), Below = g.Count(r => r.Below), Rejected = g.Count(r => r.Rejected) })
            .ToListAsync(ct))
        .Select(x => (x.Key, x.Total, x.Exceeded, x.Below, x.Rejected)).ToList();

    private static StatusCountsDto ToCounts((string Group, int Total, int Exceeded, int Below) g) =>
        new(g.Total, g.Exceeded, g.Below, g.Total - g.Exceeded - g.Below);

    private static List<GroupStatusDto> Counts(IEnumerable<(string Group, int Total, int Exceeded, int Below)> groups) =>
        groups.Select(g => new GroupStatusDto(g.Group, ToCounts(g))).ToList();
}
