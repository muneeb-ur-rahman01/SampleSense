using System.Net;
using System.Net.Http.Json;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Patient;
using SampleSense.Application.DTOs.Specimen;
using SampleSense.Application.DTOs.Thresholds;
using SampleSense.Domain.Enums;

namespace SampleSense.Tests.IntegrationTests;

public class SpecimenWorkflowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private sealed record Setup(HttpClient Admin, int PatientId, int TypeId, int UnitId, int EncounterId, int ServiceId,
        int OrderableWithThreshold, int OrderableWithoutThreshold);

    private async Task<Setup> ArrangeAsync()
    {
        var admin = await factory.AdminAsync();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var typeId = await admin.CreateLookupAsync("specimen-types", $"Blood-{suffix}");
        var unitId = await admin.CreateLookupAsync("nursing-units", $"U-{suffix}");
        var encounterId = await admin.CreateLookupAsync("encounter-types", $"Inpatient-{suffix}");
        var serviceId = await admin.CreateLookupAsync("medical-services", $"Medical-{suffix}");
        var withThreshold = await admin.CreateLookupAsync("orderables", $"Potassium-{suffix}");
        var withoutThreshold = await admin.CreateLookupAsync("orderables", $"NoThreshold-{suffix}");

        var threshold = await admin.PostAsJsonAsync("/api/thresholds",
            new CreateThresholdRequest(withThreshold, 250m, new DateOnly(2026, 1, 1), null));
        Assert.Equal(HttpStatusCode.Created, threshold.StatusCode);

        var patient = await admin.PostAsJsonAsync("/api/patients", new CreatePatientRequest($"PAT-{suffix}", Sex.Female));
        Assert.Equal(HttpStatusCode.Created, patient.StatusCode);
        var patientId = (await patient.Content.ReadFromJsonAsync<PatientDto>())!.Id;

        return new Setup(admin, patientId, typeId, unitId, encounterId, serviceId, withThreshold, withoutThreshold);
    }

    private static CreateSpecimenRequest SpecimenRequest(Setup s, string code, params int[] orderables) => new(
        code, s.PatientId, null, s.TypeId, null, s.UnitId, s.EncounterId, s.ServiceId, 52, AgeCategory.Exact,
        new DateOnly(2026, 3, 1), new TimeOnly(9, 15),
        orderables.Select((o, i) => new CreateSpecimenOrderRequest($"{code}-O{i}", o)).ToList());

    [Fact]
    public async Task FullWorkflow_StatusesStaySeparate()
    {
        var s = await ArrangeAsync();
        var technician = await factory.ClientWithRoleAsync("LabTechnician");
        var code = $"SPEC-{Guid.NewGuid():N}"[..20];

        // Technician registers the specimen: no results yet -> Unknown, no actual outcome.
        var created = await technician.PostAsJsonAsync("/api/specimens",
            SpecimenRequest(s, code, s.OrderableWithThreshold, s.OrderableWithoutThreshold));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var specimen = (await created.Content.ReadFromJsonAsync<SpecimenDetailDto>())!;
        Assert.Equal(HemolysisBasedStatus.Unknown, specimen.HemolysisBasedStatus);
        Assert.Null(specimen.ActualOutcome.Status);

        // HI 300 >= threshold 250 in effect on 2026-03-01 -> ThresholdExceeded.
        var withThreshold = specimen.Orders.Single(o => o.OrderableId == s.OrderableWithThreshold);
        var result = await (await technician.PostAsJsonAsync(
            $"/api/specimen-orders/{withThreshold.Id}/hemolysis-result", new RecordHemolysisResultRequest(300m)))
            .Content.ReadFromJsonAsync<HemolysisResultDto>();
        Assert.Equal(HemolysisBasedStatus.ThresholdExceeded, result!.HemolysisBasedStatus);
        Assert.Equal(250m, result.AppliedThresholdValue);
        Assert.Equal("RuleDerived", result.StatusBasis);

        // No threshold for this orderable -> Unknown, never guessed.
        var noThreshold = specimen.Orders.Single(o => o.OrderableId == s.OrderableWithoutThreshold);
        var unknown = await (await technician.PostAsJsonAsync(
            $"/api/specimen-orders/{noThreshold.Id}/hemolysis-result", new RecordHemolysisResultRequest(5m)))
            .Content.ReadFromJsonAsync<HemolysisResultDto>();
        Assert.Equal(HemolysisBasedStatus.Unknown, unknown!.HemolysisBasedStatus);
        Assert.Null(unknown.AppliedThresholdValue);

        // Results are never overwritten.
        var overwrite = await technician.PostAsJsonAsync(
            $"/api/specimen-orders/{withThreshold.Id}/hemolysis-result", new RecordHemolysisResultRequest(10m));
        Assert.Equal(HttpStatusCode.Conflict, overwrite.StatusCode);

        // A technician cannot record a verified outcome; a lab manager can.
        var outcome = new SetActualOutcomeRequest(ActualSampleStatus.Accepted, null);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await technician.PutAsJsonAsync($"/api/specimens/{specimen.Id}/actual-outcome", outcome)).StatusCode);

        var manager = await factory.ClientWithRoleAsync("LabManager");
        var verified = await (await manager.PutAsJsonAsync($"/api/specimens/{specimen.Id}/actual-outcome", outcome))
            .Content.ReadFromJsonAsync<SpecimenDetailDto>();

        // The verified outcome (Accepted) and the rule-derived status (ThresholdExceeded) coexist independently.
        Assert.Equal(ActualSampleStatus.Accepted, verified!.ActualOutcome.Status);
        Assert.NotNull(verified.ActualOutcome.VerifiedByUserId);
        Assert.NotNull(verified.ActualOutcome.VerifiedAt);
        Assert.Equal(HemolysisBasedStatus.ThresholdExceeded, verified.HemolysisBasedStatus);
    }

    [Fact]
    public async Task Rejection_RequiresReason()
    {
        var s = await ArrangeAsync();
        var created = await s.Admin.PostAsJsonAsync("/api/specimens", SpecimenRequest(s, $"REJ-{Guid.NewGuid():N}"[..20], s.OrderableWithThreshold));
        var specimen = (await created.Content.ReadFromJsonAsync<SpecimenDetailDto>())!;

        var noReason = await s.Admin.PutAsJsonAsync($"/api/specimens/{specimen.Id}/actual-outcome",
            new SetActualOutcomeRequest(ActualSampleStatus.Rejected, null));
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        var awaiting = await s.Admin.GetFromJsonAsync<PagedResult<SpecimenSummaryDto>>(
            $"/api/specimens?awaitingOutcome=true&search={specimen.SpecimenCode}");
        Assert.Single(awaiting!.Items);
    }

    [Fact]
    public async Task Viewer_CannotRegisterSpecimens()
    {
        var s = await ArrangeAsync();
        var viewer = await factory.ClientWithRoleAsync("Viewer");

        var response = await viewer.PostAsJsonAsync("/api/specimens", SpecimenRequest(s, "VIEWER-SPEC", s.OrderableWithThreshold));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/specimens")).StatusCode);
    }

    [Fact]
    public async Task InvalidSpecimen_ReturnsValidationErrors()
    {
        var s = await ArrangeAsync();
        var request = SpecimenRequest(s, "BAD-SPEC", s.OrderableWithThreshold) with
        {
            PatientAgeYears = 95,
            PatientAgeCategory = AgeCategory.Over89,
            CollectionDate = new DateOnly(2099, 1, 1),
        };

        var response = await s.Admin.PostAsJsonAsync("/api/specimens", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("PatientAgeYears", body);
        Assert.Contains("CollectionDate", body);
    }
}
