using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.DatasetImport;
using SampleSense.Application.DTOs.Specimen;
using SampleSense.Domain.Enums;

namespace SampleSense.Tests.IntegrationTests;

/// <summary>Imports a tiny hand-made processed dataset (same format as clean_data.py output).</summary>
public class DatasetImportTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Dictionary<string, string> Files = new()
    {
        ["patients_clean.csv"] = """
            PATIENT_ID,PATIENT_SEX
            P1,Female
            P2,Male
            """,
        ["specimens_clean.csv"] = """
            SPECIMEN_ID,PATIENT_ID,COLLECTOR_ID,SPECIMEN_TYPE,DRAW_SITE,NURSING_UNIT,ENCOUNTER_TYPE,MEDICAL_SERVICE,COLLECTION_DAY,COLLECTION_TIME,PATIENT_AGE_YEARS,PATIENT_AGE_CATEGORY,CONFLICT_FIELDS,HAS_SOURCE_CONFLICT
            S1,P1,C1,Blood,,U1,Inpatient,Medical,6,08:00:00,44,Exact,,False
            S2,P2,,Blood,"antecubital, right",U2,Emergency,Oncology,7,09:30:00,,Over89,COLLECTION_TIME,True
            """,
        ["orders_clean.csv"] = """
            ORDER_ID,SPECIMEN_ID,ORDERABLE,HEMOLYSIS_INDEX,HAS_SOURCE_CONFLICT
            O1,S1,LD,150.0,False
            O2,S1,Basic Met Plas,20.0,False
            O3,S2,LD,,True
            """,
        ["thresholds_clean.csv"] = """
            ORDERABLE,HI_REDRAW_THRESHOLD
            LD,100
            Basic Met Plas,250
            """,
        ["redraw_costs_clean.csv"] = """
            ENCOUNTER_TYPE,REDRAW_COST
            Inpatient,357.15
            Emergency,600.0
            """,
    };

    private void WriteDataset()
    {
        foreach (var (name, content) in Files)
            File.WriteAllText(Path.Combine(factory.ProcessedFolder, name), content.ReplaceLineEndings("\n") + "\n");

        var report = new
        {
            rawFiles = new Dictionary<string, string> { ["hemolysis_index_results.csv"] = new string('a', 64) },
            processedFiles = Files.Keys.ToDictionary(n => n, n =>
                Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(factory.ProcessedFolder, n))))),
            counts = new { rowsRead = 5, exactDuplicatesRemoved = 1, orderDuplicateRowsRemoved = 1 },
        };
        File.WriteAllText(Path.Combine(factory.ProcessedFolder, "cleaning_report.json"), JsonSerializer.Serialize(report));
    }

    [Fact]
    public async Task Import_VerifiesFiles_LoadsData_AndCannotRunTwice()
    {
        var admin = await factory.AdminAsync();
        WriteDataset();

        // 1. A hand-edited processed file is refused and nothing is imported.
        var ordersPath = Path.Combine(factory.ProcessedFolder, "orders_clean.csv");
        var original = File.ReadAllText(ordersPath);
        File.WriteAllText(ordersPath, original.Replace("150.0", "15.0"));
        var tampered = await admin.PostAsync("/api/dataset-imports/kaggle", null);
        Assert.Equal(HttpStatusCode.Conflict, tampered.StatusCode);
        File.WriteAllText(ordersPath, original);

        // 2. A valid import succeeds and records lineage.
        var response = await admin.PostAsync("/api/dataset-imports/kaggle", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var run = await response.Content.ReadFromJsonAsync<DatasetImportDto>();
        Assert.Equal(ImportStatus.Completed, run!.Status);
        Assert.Equal(3, run.RowsImported);
        Assert.Equal(2, run.ConflictsFlagged); // S2 (specimen) + O3 (order)

        // 3. Rule-derived statuses: S1 has LD 150 >= 100 -> exceeded; S2 has no HI -> unknown.
        var exceeded = await admin.GetFromJsonAsync<PagedResult<SpecimenSummaryDto>>("/api/specimens?hemolysisStatus=ThresholdExceeded");
        var unknown = await admin.GetFromJsonAsync<PagedResult<SpecimenSummaryDto>>("/api/specimens?hemolysisStatus=Unknown");
        Assert.Equal("S1", Assert.Single(exceeded!.Items).SpecimenCode);
        Assert.Equal("S2", Assert.Single(unknown!.Items).SpecimenCode);

        // 4. No actual laboratory outcomes are invented; censored age and conflict flag are preserved.
        var s2 = await admin.GetFromJsonAsync<SpecimenDetailDto>($"/api/specimens/{unknown.Items[0].Id}");
        Assert.Null(s2!.ActualOutcome.Status);
        Assert.Equal(AgeCategory.Over89, s2.PatientAgeCategory);
        Assert.Null(s2.PatientAgeYears);
        Assert.Null(s2.CollectionDate);
        Assert.Equal("antecubital, right", s2.DrawSite);
        Assert.True(s2.HasSourceDataConflict);

        // 5. The same file cannot be imported twice.
        var again = await admin.PostAsync("/api/dataset-imports/kaggle", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Import_RequiresAdmin()
    {
        var technician = await factory.ClientWithRoleAsync("LabTechnician");
        var response = await technician.PostAsync("/api/dataset-imports/kaggle", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
