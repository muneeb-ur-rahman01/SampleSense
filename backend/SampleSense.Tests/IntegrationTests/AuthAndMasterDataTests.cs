using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SampleSense.Application.DTOs.Auth;
using SampleSense.Application.DTOs.MasterData;
using SampleSense.Application.DTOs.Thresholds;
using SampleSense.Application.DTOs.Users;

namespace SampleSense.Tests.IntegrationTests;

public class AuthAndMasterDataTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string StaffPassword = "Staff-Passw0rd!";

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 9)];

    private async Task<HttpResponseMessage> LoginRawAsync(string email, string password) =>
        await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

    private async Task<HttpClient> ClientForAsync(string email, string password)
    {
        var response = await LoginRawAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    private Task<HttpClient> AdminAsync() => ClientForAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

    private async Task<UserDto> CreateUserAsync(HttpClient admin, string role)
    {
        var email = $"{Unique("user")}@samplesense.test";
        var response = await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "Test User", StaffPassword, role));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UserDto>())!;
    }

    [Fact]
    public async Task Health_IsAvailableWithoutLogin()
    {
        var response = await factory.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/master-data/orderables");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await LoginRawAsync(ApiFactory.AdminEmail, "Wrong-Passw0rd!");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SeededAdmin_CanLogin_AndHasAdminRole()
    {
        var admin = await AdminAsync();
        var me = await admin.GetFromJsonAsync<CurrentUserDto>("/api/auth/me");
        Assert.Contains("Admin", me!.Roles);
    }

    [Fact]
    public async Task Account_IsLockedOut_AfterFiveFailedAttempts()
    {
        var user = await CreateUserAsync(await AdminAsync(), "Viewer");
        for (var i = 0; i < 5; i++)
        {
            await LoginRawAsync(user.Email, "Wrong-Passw0rd!");
        }

        var response = await LoginRawAsync(user.Email, StaffPassword); // correct password, but locked
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CreatesLookupItem_AndDuplicateIsRejected()
    {
        var admin = await AdminAsync();
        var name = Unique("Unit");

        var created = await admin.PostAsJsonAsync("/api/master-data/nursing-units", new SaveLookupItemRequest(name));
        var duplicate = await admin.PostAsJsonAsync("/api/master-data/nursing-units", new SaveLookupItemRequest($"  {name} "));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task DeactivatedLookupItem_IsHiddenUnlessRequested()
    {
        var admin = await AdminAsync();
        var item = await (await admin.PostAsJsonAsync("/api/master-data/draw-sites",
            new SaveLookupItemRequest(Unique("Site")))).Content.ReadFromJsonAsync<LookupItemDto>();

        await admin.PutAsJsonAsync($"/api/master-data/draw-sites/{item!.Id}/status", new { isActive = false });

        var active = await admin.GetFromJsonAsync<List<LookupItemDto>>("/api/master-data/draw-sites");
        var all = await admin.GetFromJsonAsync<List<LookupItemDto>>("/api/master-data/draw-sites?includeInactive=true");
        Assert.DoesNotContain(active!, i => i.Id == item.Id);
        Assert.Contains(all!, i => i.Id == item.Id && !i.IsActive);
    }

    [Fact]
    public async Task UnknownLookupType_Returns404()
    {
        var admin = await AdminAsync();
        var response = await admin.GetAsync("/api/master-data/not-a-table");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_CanRead_ButCannotWriteOrManageUsers()
    {
        var admin = await AdminAsync();
        var viewerUser = await CreateUserAsync(admin, "Viewer");
        var viewer = await ClientForAsync(viewerUser.Email, StaffPassword);

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/master-data/orderables")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await viewer.PostAsJsonAsync("/api/master-data/orderables", new SaveLookupItemRequest("X"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task DeactivatedUser_ExistingTokenStopsWorking()
    {
        var admin = await AdminAsync();
        var user = await CreateUserAsync(admin, "LabTechnician");
        var client = await ClientForAsync(user.Email, StaffPassword);

        await admin.PutAsJsonAsync($"/api/users/{user.Id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginRawAsync(user.Email, StaffPassword)).StatusCode);
    }

    [Fact]
    public async Task Admin_CannotDeactivateThemself()
    {
        var admin = await AdminAsync();
        var me = await admin.GetFromJsonAsync<CurrentUserDto>("/api/auth/me");

        var response = await admin.PutAsJsonAsync($"/api/users/{me!.Id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Thresholds_NewVersionClosesPrevious_AndBackdatingIsRejected()
    {
        var admin = await AdminAsync();
        var orderable = await (await admin.PostAsJsonAsync("/api/master-data/orderables",
            new SaveLookupItemRequest(Unique("Test")))).Content.ReadFromJsonAsync<LookupItemDto>();

        var v1 = await admin.PostAsJsonAsync("/api/thresholds",
            new CreateThresholdRequest(orderable!.Id, 250m, new DateOnly(2026, 1, 1), "initial"));
        var v2 = await admin.PostAsJsonAsync("/api/thresholds",
            new CreateThresholdRequest(orderable.Id, 300m, new DateOnly(2026, 6, 1), "raised"));
        var backdated = await admin.PostAsJsonAsync("/api/thresholds",
            new CreateThresholdRequest(orderable.Id, 100m, new DateOnly(2026, 3, 1), null));

        Assert.Equal(HttpStatusCode.Created, v1.StatusCode);
        Assert.Equal(HttpStatusCode.Created, v2.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, backdated.StatusCode);

        var march = await admin.GetFromJsonAsync<ThresholdDto>($"/api/thresholds/in-effect?orderableId={orderable.Id}&date=2026-03-01");
        var july = await admin.GetFromJsonAsync<ThresholdDto>($"/api/thresholds/in-effect?orderableId={orderable.Id}&date=2026-07-01");
        var before = await admin.GetAsync($"/api/thresholds/in-effect?orderableId={orderable.Id}&date=2025-12-31");

        Assert.Equal(250m, march!.ThresholdValue);
        Assert.Equal(new DateOnly(2026, 6, 1), march.EffectiveTo);
        Assert.Equal(300m, july!.ThresholdValue);
        Assert.Equal(HttpStatusCode.NotFound, before.StatusCode);
    }

    [Fact]
    public async Task InvalidThresholdRequest_Returns400()
    {
        var admin = await AdminAsync();
        var response = await admin.PostAsJsonAsync("/api/thresholds",
            new { orderableId = 1, thresholdValue = -5, effectiveFrom = "2026-01-01" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
