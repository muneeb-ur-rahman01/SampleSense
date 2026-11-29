using System.Net;
using System.Net.Http.Json;
using SampleSense.Application.DTOs.Audit;
using SampleSense.Application.DTOs.Auth;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Patient;
using SampleSense.Application.DTOs.Prediction;
using SampleSense.Application.DTOs.Reports;
using SampleSense.Application.DTOs.Specimen;
using SampleSense.Application.DTOs.Users;
using SampleSense.Domain.Enums;

namespace SampleSense.Tests.IntegrationTests;

/// <summary>
/// Predictions (with a fake ML service), model governance, reports and audit logging.
/// Tests in this class share one database and one fake ML client, so they run sequentially and
/// each test sets the fake's behaviour it needs.
/// </summary>
public class PredictionAndReportingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<(HttpClient Admin, int SpecimenId)> SpecimenAsync()
    {
        var admin = await factory.AdminAsync();
        var s = Guid.NewGuid().ToString("N")[..8];
        var orderable = await admin.CreateLookupAsync("orderables", $"LD-{s}");
        var patient = await (await admin.PostAsJsonAsync("/api/patients", new CreatePatientRequest($"P-{s}", Sex.Male)))
            .Content.ReadFromJsonAsync<PatientDto>();

        var request = new CreateSpecimenRequest($"S-{s}", patient!.Id, null,
            await admin.CreateLookupAsync("specimen-types", $"Blood-{s}"), null,
            await admin.CreateLookupAsync("nursing-units", $"U-{s}"),
            await admin.CreateLookupAsync("encounter-types", $"Inpatient-{s}"),
            await admin.CreateLookupAsync("medical-services", $"Medical-{s}"),
            null, AgeCategory.Over89, new DateOnly(2026, 2, 1), new TimeOnly(7, 30),
            [new CreateSpecimenOrderRequest($"O-{s}", orderable)]);
        var specimen = await (await admin.PostAsJsonAsync("/api/specimens", request)).Content.ReadFromJsonAsync<SpecimenDetailDto>();
        return (admin, specimen!.Id);
    }

    private async Task<MLModelVersionDto> RegisterAndActivateAsync(HttpClient admin, string version, bool calibrated)
    {
        factory.ML.Outcome = MLCallOutcome.Success;
        factory.ML.ModelVersion = version;
        factory.ML.ArtifactSha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(version)));
        factory.ML.IsCalibrated = calibrated;
        var model = await (await admin.PostAsync("/api/ml-models/sync", null)).Content.ReadFromJsonAsync<MLModelVersionDto>();
        Assert.False(model!.IsActive); // registration never activates
        var activated = await (await admin.PutAsync($"/api/ml-models/{model.Id}/activate", null)).Content.ReadFromJsonAsync<MLModelVersionDto>();
        Assert.True(activated!.IsActive);
        return activated;
    }

    private static async Task<PredictionDto> PredictAsync(HttpClient client, int specimenId)
    {
        var response = await client.PostAsync($"/api/specimens/{specimenId}/predictions", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PredictionDto>())!;
    }

    [Fact]
    public async Task UnavailableService_IsRecorded_AndNothingIsFabricated()
    {
        var (admin, specimenId) = await SpecimenAsync();
        factory.ML.Outcome = MLCallOutcome.Unavailable;

        var prediction = await PredictAsync(admin, specimenId);

        Assert.Equal(PredictionStatus.ServiceUnavailable, prediction.PredictionStatus);
        Assert.Null(prediction.PredictedRiskLevel);
        Assert.Null(prediction.RiskProbability);
        Assert.Null(prediction.ModelVersion);
        Assert.Equal(PredictedRedrawRisk.Unknown, prediction.PredictedRedrawRisk);
    }

    [Fact]
    public async Task OnlyActiveRegisteredModel_IsAccepted_AndOnlyCollectionTimeFeaturesAreSent()
    {
        var (admin, specimenId) = await SpecimenAsync();
        await RegisterAndActivateAsync(admin, $"active-{Guid.NewGuid():N}"[..20], calibrated: true);

        var completed = await PredictAsync(admin, specimenId);
        Assert.Equal(PredictionStatus.Completed, completed.PredictionStatus);
        Assert.Equal(RiskLevel.High, completed.PredictedRiskLevel);
        Assert.Equal(0.1235m, completed.RiskProbability); // rounded to 4 decimals
        Assert.Equal(PredictedRedrawRisk.True, completed.PredictedRedrawRisk);

        var sent = factory.ML.LastRequest!.Features;
        Assert.Equal("Over89", sent.PatientAgeCategory);
        Assert.Null(sent.PatientAgeYears);
        Assert.Equal("07:30", sent.CollectionTime);

        // The service now answers with a version that is not registered -> refused, recorded as Failed.
        factory.ML.ModelVersion = "unregistered-model";
        var refused = await PredictAsync(admin, specimenId);
        Assert.Equal(PredictionStatus.Failed, refused.PredictionStatus);
        Assert.Null(refused.PredictedRiskLevel);
        Assert.Contains("not registered", refused.ErrorMessage);
    }

    [Fact]
    public async Task UncalibratedModel_NeverStoresProbability()
    {
        var (admin, specimenId) = await SpecimenAsync();
        await RegisterAndActivateAsync(admin, $"uncal-{Guid.NewGuid():N}"[..20], calibrated: false);

        var prediction = await PredictAsync(admin, specimenId);

        Assert.Equal(PredictionStatus.Completed, prediction.PredictionStatus);
        Assert.Null(prediction.RiskProbability);
    }

    [Fact]
    public async Task ActivatingAModel_DeactivatesThePreviousOne()
    {
        var admin = await factory.AdminAsync();
        var first = await RegisterAndActivateAsync(admin, $"first-{Guid.NewGuid():N}"[..20], true);
        var second = await RegisterAndActivateAsync(admin, $"second-{Guid.NewGuid():N}"[..20], true);

        var models = await admin.GetFromJsonAsync<List<MLModelVersionDto>>("/api/ml-models");
        Assert.Single(models!, m => m.IsActive);
        Assert.True(models!.Single(m => m.Id == second.Id).IsActive);
        Assert.False(models!.Single(m => m.Id == first.Id).IsActive);
    }

    [Fact]
    public async Task Prediction_NeverChangesVerifiedOutcomeOrResults()
    {
        var (admin, specimenId) = await SpecimenAsync();
        await RegisterAndActivateAsync(admin, $"noeffect-{Guid.NewGuid():N}"[..20], true);

        await PredictAsync(admin, specimenId);
        var specimen = await admin.GetFromJsonAsync<SpecimenDetailDto>($"/api/specimens/{specimenId}");

        Assert.Null(specimen!.ActualOutcome.Status);
        Assert.All(specimen.Orders, o => Assert.Null(o.Result));
    }

    [Fact]
    public async Task Changes_AreAudited_WithUser()
    {
        var admin = await factory.AdminAsync();
        var code = $"AUD-{Guid.NewGuid():N}"[..16];
        var patient = await (await admin.PostAsJsonAsync("/api/patients", new CreatePatientRequest(code, Sex.Female)))
            .Content.ReadFromJsonAsync<PatientDto>();

        var logs = await admin.GetFromJsonAsync<PagedResult<AuditLogDto>>(
            $"/api/audit-logs?entityName=Patient&entityId={patient!.Id}");
        var entry = Assert.Single(logs!.Items);
        Assert.Equal("Create", entry.Action);
        Assert.NotNull(entry.UserId);
        Assert.Contains(code, entry.NewValuesJson);
    }

    [Fact]
    public async Task Reports_AreAvailable_AndCollectorAnalyticsAreRestricted()
    {
        await SpecimenAsync();
        var viewer = await factory.ClientWithRoleAsync("Viewer");

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/reports/hemolysis?groupBy=Orderable")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/reports/redraw-costs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/collectors/analytics")).StatusCode);

        var manager = await factory.ClientWithRoleAsync("LabManager");
        var analytics = await manager.GetFromJsonAsync<CollectorAnalyticsDto>("/api/collectors/analytics?minSpecimens=1");
        Assert.NotNull(analytics);
    }

    [Fact]
    public async Task Passwords_CanBeChanged_AndResetByAdmin()
    {
        var admin = await factory.AdminAsync();
        var email = $"pw-{Guid.NewGuid():N}@samplesense.test";
        var user = await (await admin.PostAsJsonAsync("/api/users",
            new CreateUserRequest(email, "Password User", ApiClientExtensions.StaffPassword, "Viewer"))).Content.ReadFromJsonAsync<UserDto>();

        var self = await factory.ClientForAsync(email, ApiClientExtensions.StaffPassword);
        var wrong = await self.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequest("Not-The-Passw0rd!", "New-Passw0rd-123!"));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        var changed = await self.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequest(ApiClientExtensions.StaffPassword, "New-Passw0rd-123!"));
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        await factory.ClientForAsync(email, "New-Passw0rd-123!");

        var reset = await admin.PutAsJsonAsync($"/api/users/{user!.Id}/password", new ResetPasswordRequest("Reset-Passw0rd-456!"));
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        await factory.ClientForAsync(email, "Reset-Passw0rd-456!");
    }
}
