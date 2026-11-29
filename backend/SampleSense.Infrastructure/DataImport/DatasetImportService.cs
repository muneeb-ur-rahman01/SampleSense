using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.DatasetImport;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Persistence;
using SampleSense.Infrastructure.Persistence.Interceptors;

namespace SampleSense.Infrastructure.DataImport;

/// <summary>
/// Loads the cleaned Kaggle dataset into SQL Server.
/// - Verifies the processed files against the SHA-256 hashes in cleaning_report.json (no hand-edited files).
/// - Refuses to import the same raw file twice, or to run while another import is running.
/// - All data is written in ONE transaction: the import either fully succeeds or leaves no data behind.
/// - Imported hemolysis statuses use the single domain rule (HemolysisRule) with the baseline thresholds.
/// - ActualSampleStatus is NOT set: the dataset contains no verified laboratory outcomes.
/// </summary>
public sealed class DatasetImportService(
    AppDbContext db,
    IOptions<DatasetImportOptions> options,
    IHostEnvironment environment,
    TimeProvider clock,
    AuditScope auditScope,
    ILogger<DatasetImportService> logger) : IDatasetImportService
{
    public const string SourceName = "Kaggle hemolysis dataset";
    private const string RawMainFile = "hemolysis_index_results.csv";
    private const string ReportFile = "cleaning_report.json";
    private static readonly string[] RequiredFiles =
        ["patients_clean.csv", "specimens_clean.csv", "orders_clean.csv", "thresholds_clean.csv", "redraw_costs_clean.csv"];

    public async Task<IReadOnlyList<DatasetImportDto>> ListAsync(CancellationToken ct) =>
        (await db.DatasetImports.AsNoTracking().OrderByDescending(i => i.Id).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<DatasetImportDto> ImportKaggleDatasetAsync(Guid importedByUserId, CancellationToken ct)
    {
        var folder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.ProcessedFolder));
        var report = await ReadAndVerifyReportAsync(folder, ct);
        var rawSha = report.RawFiles.GetValueOrDefault(RawMainFile)
            ?? throw new DomainRuleException($"{ReportFile} does not contain the hash of {RawMainFile}.");

        if (await db.DatasetImports.AnyAsync(i => i.Status == ImportStatus.Running, ct))
            throw new ConflictException("Another dataset import is currently running.");
        if (await db.DatasetImports.AnyAsync(i => i.FileSha256 == rawSha && i.Status == ImportStatus.Completed, ct))
            throw new ConflictException("This dataset file has already been imported.");

        var run = new DatasetImport
        {
            SourceName = SourceName,
            FileName = RawMainFile,
            FileSha256 = rawSha,
            RowsRead = report.Counts.RowsRead,
            ExactDuplicatesRemoved = report.Counts.ExactDuplicatesRemoved,
            OrderDuplicatesResolved = report.Counts.OrderDuplicateRowsRemoved,
            Status = ImportStatus.Running,
            ImportedByUserId = importedByUserId,
            StartedAt = clock.GetUtcNow().UtcDateTime,
        };
        db.DatasetImports.Add(run);
        await db.SaveChangesAsync(ct);
        var importId = run.Id;

        ImportSummary summary;
        try
        {
            // Row-level auditing is switched off for the bulk load (~230k rows). The run itself is audited
            // (the DatasetImports row creation/update above and below), and every imported row carries DatasetImportId.
            using (auditScope.Suppress())
            {
                summary = await ImportDataAsync(folder, importId, ct);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Dataset import {ImportId} failed", importId);
            await FinishAsync(importId, ImportStatus.Failed, null, Truncate($"Failed: {ex.Message}", 1000));
            throw;
        }

        logger.LogInformation("Dataset import {ImportId} completed: {Summary}", importId, summary);
        return await FinishAsync(importId, ImportStatus.Completed, summary, summary.ToString());
    }

    // ----------------------------------------------------------------------------------------------
    private async Task<ImportSummary> ImportDataAsync(string folder, int importId, CancellationToken ct)
    {
        var thresholds = ReadCsv<ThresholdRow>(folder, "thresholds_clean.csv");
        var costs = ReadCsv<CostRow>(folder, "redraw_costs_clean.csv");
        var patients = ReadCsv<PatientRow>(folder, "patients_clean.csv");
        var specimens = ReadCsv<SpecimenRow>(folder, "specimens_clean.csv");
        var orders = ReadCsv<OrderRow>(folder, "orders_clean.csv");

        db.ChangeTracker.AutoDetectChangesEnabled = false; // large insert: avoid repeated change scans
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // 1. Master data (get-or-create).
            var orderableIds = await EnsureLookupsAsync<Orderable>(
                thresholds.Select(t => t.Orderable).Concat(orders.Select(o => o.Orderable)), ct);
            var encounterIds = await EnsureLookupsAsync<EncounterType>(
                costs.Select(c => c.EncounterType).Concat(specimens.Select(s => s.EncounterType)), ct);
            var unitIds = await EnsureLookupsAsync<NursingUnit>(specimens.Select(s => s.NursingUnit), ct);
            var serviceIds = await EnsureLookupsAsync<MedicalService>(specimens.Select(s => s.MedicalService), ct);
            var typeIds = await EnsureLookupsAsync<SpecimenType>(specimens.Select(s => s.SpecimenType), ct);
            var siteIds = await EnsureLookupsAsync<DrawSite>(specimens.Select(s => Clean(s.DrawSite)).OfType<string>(), ct);
            var collectorIds = await EnsureCollectorsAsync(specimens.Select(s => Clean(s.CollectorId)).OfType<string>(), ct);

            // 2. Baseline thresholds and costs (EffectiveFrom = null: the source gives no start date).
            var thresholdsAdded = await EnsureBaselineThresholdsAsync(thresholds, orderableIds, importId, ct);
            var costsAdded = await EnsureBaselineCostsAsync(costs, encounterIds, ct);
            var baseline = await db.HemolysisThresholds.AsNoTracking()
                .Where(t => t.EffectiveFrom == null)
                .ToDictionaryAsync(t => t.OrderableId, t => (t.Id, t.ThresholdValue), ct);

            // 3. Patients (get-or-create; minimum necessary: code and sex).
            var patientIds = await EnsurePatientsAsync(patients, ct);

            // 4. Never merge into existing clinical records.
            await EnsureNoExistingCodesAsync(specimens, orders, ct);

            // 5. Specimens with their orders and rule-derived hemolysis results, in batches.
            var ordersBySpecimen = orders.ToLookup(o => o.SpecimenId, StringComparer.Ordinal);
            var orphanOrders = orders.Select(o => o.SpecimenId).Except(specimens.Select(s => s.SpecimenId)).Count();
            if (orphanOrders > 0)
                throw new DomainRuleException($"{orphanOrders} orders reference specimens missing from specimens_clean.csv.");

            int ordersImported = 0, conflicts = 0;
            foreach (var batch in specimens.Chunk(options.Value.BatchSize))
            {
                foreach (var row in batch)
                {
                    var specimen = new Specimen
                    {
                        SpecimenCode = row.SpecimenId,
                        PatientId = patientIds[row.PatientId],
                        CollectorId = Clean(row.CollectorId) is { } c ? collectorIds[c] : null,
                        SpecimenTypeId = typeIds[row.SpecimenType],
                        DrawSiteId = Clean(row.DrawSite) is { } d ? siteIds[d] : null,
                        NursingUnitId = unitIds[row.NursingUnit],
                        EncounterTypeId = encounterIds[row.EncounterType],
                        MedicalServiceId = serviceIds[row.MedicalService],
                        PatientAgeCategory = Enum.Parse<AgeCategory>(row.PatientAgeCategory),
                        PatientAgeYears = row.PatientAgeYears is int years ? (byte)years : null,
                        CollectionDate = null, // the source has day-of-month only; no date is invented
                        CollectionDayOfMonth = (byte)row.CollectionDay,
                        CollectionTime = TimeOnly.ParseExact(row.CollectionTime, "HH:mm:ss", CultureInfo.InvariantCulture),
                        ActualSampleStatus = null, // no verified laboratory outcome in the dataset
                        HasSourceDataConflict = row.HasSourceConflict,
                        DatasetImportId = importId,
                    };
                    if (row.HasSourceConflict) conflicts++;

                    foreach (var order in ordersBySpecimen[row.SpecimenId])
                    {
                        var orderableId = orderableIds[order.Orderable];
                        var (thresholdId, thresholdValue) = baseline[orderableId];
                        specimen.Orders.Add(new SpecimenOrder
                        {
                            OrderCode = order.OrderId,
                            OrderableId = orderableId,
                            HasSourceDataConflict = order.HasSourceConflict,
                            HemolysisResult = new HemolysisResult
                            {
                                HemolysisIndex = order.HemolysisIndex,
                                HemolysisThresholdId = thresholdId,
                                AppliedThresholdValue = thresholdValue,
                                HemolysisBasedStatus = HemolysisRule.Evaluate(order.HemolysisIndex, thresholdValue),
                                StatusRule = HemolysisRule.Description,
                                ResultSource = ResultSource.Imported,
                            },
                        });
                        ordersImported++;
                        if (order.HasSourceConflict) conflicts++;
                    }

                    db.Specimens.Add(specimen);
                }

                await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear(); // keep memory flat across batches
            }

            await transaction.CommitAsync(ct);

            return new ImportSummary(patientIds.Count, specimens.Count, ordersImported, conflicts, thresholdsAdded, costsAdded);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            db.ChangeTracker.Clear();
            db.ChangeTracker.AutoDetectChangesEnabled = true;
        }
    }

    private async Task<Dictionary<string, int>> EnsureLookupsAsync<T>(IEnumerable<string> values, CancellationToken ct)
        where T : class, ILookupEntity, new()
    {
        var existing = (await db.Set<T>().ToListAsync(ct))
            .ToDictionary(e => e.LookupValue, StringComparer.OrdinalIgnoreCase);
        var missing = values.Select(v => v.Trim()).Where(v => v.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).Where(v => !existing.ContainsKey(v)).ToList();

        foreach (var value in missing)
        {
            var entity = new T { LookupValue = value, IsActive = true };
            db.Set<T>().Add(entity);
            existing[value] = entity;
        }
        await db.SaveChangesAsync(ct);

        return existing.ToDictionary(e => e.Key, e => e.Value.Id, StringComparer.OrdinalIgnoreCase);
    }

    private async Task<Dictionary<string, int>> EnsureCollectorsAsync(IEnumerable<string> codes, CancellationToken ct)
    {
        var existing = (await db.Collectors.ToListAsync(ct)).ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var code in codes.Distinct(StringComparer.OrdinalIgnoreCase).Where(c => !existing.ContainsKey(c)))
        {
            var collector = new Collector { Code = code, IsActive = true };
            db.Collectors.Add(collector);
            existing[code] = collector;
        }
        await db.SaveChangesAsync(ct);
        return existing.ToDictionary(e => e.Key, e => e.Value.Id, StringComparer.OrdinalIgnoreCase);
    }

    private async Task<int> EnsureBaselineThresholdsAsync(
        IReadOnlyList<ThresholdRow> rows, Dictionary<string, int> orderableIds, int importId, CancellationToken ct)
    {
        var history = (await db.HemolysisThresholds.AsNoTracking().ToListAsync(ct)).ToLookup(t => t.OrderableId);
        var added = 0;
        foreach (var row in rows)
        {
            var orderableId = orderableIds[row.Orderable];
            var versions = history[orderableId].ToList();
            if (versions.Any(v => v.EffectiveFrom is null)) continue; // a baseline already exists

            db.HemolysisThresholds.Add(new HemolysisThreshold
            {
                OrderableId = orderableId,
                ThresholdValue = row.Threshold,
                EffectiveFrom = null,
                // If dated versions already exist, the baseline ends where the earliest one starts.
                EffectiveTo = versions.Count == 0 ? null : versions.Min(v => v.EffectiveFrom),
                Notes = $"Baseline from {SourceName} (import #{importId})",
            });
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    private async Task<int> EnsureBaselineCostsAsync(
        IReadOnlyList<CostRow> rows, Dictionary<string, int> encounterIds, CancellationToken ct)
    {
        var history = (await db.RedrawCosts.AsNoTracking().ToListAsync(ct)).ToLookup(c => c.EncounterTypeId);
        var added = 0;
        foreach (var row in rows)
        {
            var encounterTypeId = encounterIds[row.EncounterType];
            var versions = history[encounterTypeId].ToList();
            if (versions.Any(v => v.EffectiveFrom is null)) continue;

            db.RedrawCosts.Add(new RedrawCost
            {
                EncounterTypeId = encounterTypeId,
                Cost = row.Cost,
                EffectiveFrom = null,
                EffectiveTo = versions.Count == 0 ? null : versions.Min(v => v.EffectiveFrom),
            });
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    private async Task<Dictionary<string, int>> EnsurePatientsAsync(IReadOnlyList<PatientRow> rows, CancellationToken ct)
    {
        var existing = await db.Patients.AsNoTracking()
            .ToDictionaryAsync(p => p.PatientCode, p => p.Id, StringComparer.OrdinalIgnoreCase, ct);
        var added = rows.Where(r => !existing.ContainsKey(r.PatientId))
            .Select(r => new Patient { PatientCode = r.PatientId, Sex = Enum.Parse<Sex>(r.Sex) })
            .ToList();

        db.Patients.AddRange(added);
        await db.SaveChangesAsync(ct);
        foreach (var patient in added) existing[patient.PatientCode] = patient.Id;
        db.ChangeTracker.Clear();
        return existing;
    }

    private async Task EnsureNoExistingCodesAsync(
        IReadOnlyList<SpecimenRow> specimens, IReadOnlyList<OrderRow> orders, CancellationToken ct)
    {
        var specimenCodes = (await db.Specimens.Select(s => s.SpecimenCode).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var clashingSpecimens = specimens.Count(s => specimenCodes.Contains(s.SpecimenId));
        if (clashingSpecimens > 0)
            throw new ConflictException($"{clashingSpecimens} specimen codes already exist in the database; nothing was imported.");

        var orderCodes = (await db.SpecimenOrders.Select(o => o.OrderCode).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var clashingOrders = orders.Count(o => orderCodes.Contains(o.OrderId));
        if (clashingOrders > 0)
            throw new ConflictException($"{clashingOrders} order codes already exist in the database; nothing was imported.");
    }

    // ----------------------------------------------------------------------------------------------
    private static async Task<CleaningReport> ReadAndVerifyReportAsync(string folder, CancellationToken ct)
    {
        var reportPath = Path.Combine(folder, ReportFile);
        if (!File.Exists(reportPath))
            throw new DomainRuleException($"'{ReportFile}' not found in the processed folder. Run clean_data.py first.");

        await using var stream = File.OpenRead(reportPath);
        var report = await JsonSerializer.DeserializeAsync<CleaningReport>(stream, cancellationToken: ct)
            ?? throw new DomainRuleException($"'{ReportFile}' is empty or invalid.");

        foreach (var file in RequiredFiles)
        {
            var path = Path.Combine(folder, file);
            if (!File.Exists(path))
                throw new DomainRuleException($"Processed file '{file}' is missing. Run clean_data.py again.");
            if (!report.ProcessedFiles.TryGetValue(file, out var expected) ||
                !string.Equals(expected, await Sha256Async(path, ct), StringComparison.OrdinalIgnoreCase))
                throw new DomainRuleException($"Processed file '{file}' does not match {ReportFile}. Re-run clean_data.py; do not edit processed files by hand.");
        }
        return report;
    }

    private static async Task<string> Sha256Async(string path, CancellationToken ct)
    {
        await using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
    }

    private static List<T> ReadCsv<T>(string folder, string file)
    {
        using var reader = new StreamReader(Path.Combine(folder, file));
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            TrimOptions = TrimOptions.Trim,
        });
        return csv.GetRecords<T>().ToList();
    }

    private async Task<DatasetImportDto> FinishAsync(int importId, ImportStatus status, ImportSummary? summary, string notes)
    {
        db.ChangeTracker.Clear();
        var run = await db.DatasetImports.SingleAsync(i => i.Id == importId);
        run.Status = status;
        run.CompletedAt = clock.GetUtcNow().UtcDateTime;
        run.Notes = notes;
        if (summary is not null)
        {
            run.RowsImported = summary.Orders;
            run.ConflictsFlagged = summary.Conflicts;
        }
        await db.SaveChangesAsync(CancellationToken.None);
        return ToDto(run);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    private static DatasetImportDto ToDto(DatasetImport i) => new(
        i.Id, i.SourceName, i.FileName, i.FileSha256, i.RowsRead, i.RowsImported, i.ExactDuplicatesRemoved,
        i.OrderDuplicatesResolved, i.ConflictsFlagged, i.Status, i.ImportedByUserId, i.StartedAt, i.CompletedAt, i.Notes);

    private sealed record ImportSummary(int Patients, int Specimens, int Orders, int Conflicts, int ThresholdsAdded, int CostsAdded)
    {
        public override string ToString() =>
            $"Patients: {Patients}, specimens: {Specimens}, orders/results: {Orders}, conflict flags: {Conflicts}, " +
            $"baseline thresholds added: {ThresholdsAdded}, baseline costs added: {CostsAdded}. " +
            "Hemolysis statuses are rule-derived (HI >= baseline threshold). No actual laboratory outcomes imported.";
    }
}
