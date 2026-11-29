using System.Net;
using System.Net.Http.Json;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Auth;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Users;
using SampleSense.Domain.Enums;

namespace SampleSense.Tests.IntegrationTests;

/// <summary>Self-service account requests: pending until an administrator approves them and assigns a role.</summary>
public class RegistrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Register-Passw0rd!";

    private static string NewEmail() => $"reg-{Guid.NewGuid():N}@samplesense.test";

    private Task<HttpResponseMessage> RegisterAsync(string email, string password = Password, string fullName = "New Applicant") =>
        factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, fullName, password));

    private Task<HttpResponseMessage> LoginAsync(string email, string password = Password) =>
        factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

    private static async Task<UserDto> FindAsync(HttpClient admin, string email) =>
        (await admin.GetFromJsonAsync<List<UserDto>>("/api/users"))!.Single(u => u.Email == email);

    [Fact]
    public async Task Registration_creates_a_pending_account_that_cannot_sign_in()
    {
        var email = NewEmail();
        var response = await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(RegisterResponse.Submitted, (await response.Content.ReadFromJsonAsync<RegisterResponse>())!.Message);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email)).StatusCode);

        var user = await FindAsync(await factory.AdminAsync(), email);
        Assert.Equal(AccountStatus.PendingApproval, user.AccountStatus);
        Assert.False(user.IsActive);
        Assert.Empty(user.Roles);
    }

    [Fact]
    public async Task Approval_assigns_the_role_and_allows_sign_in()
    {
        var email = NewEmail();
        await RegisterAsync(email);
        var admin = await factory.AdminAsync();
        var pending = await FindAsync(admin, email);

        var approved = await admin.PutAsJsonAsync($"/api/users/{pending.Id}/approve", new ApproveUserRequest(AppRoles.Viewer));
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var user = (await approved.Content.ReadFromJsonAsync<UserDto>())!;
        Assert.Equal(AccountStatus.Approved, user.AccountStatus);
        Assert.True(user.IsActive);
        Assert.Equal([AppRoles.Viewer], user.Roles);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PutAsJsonAsync($"/api/users/{pending.Id}/approve", new ApproveUserRequest(AppRoles.Admin))).StatusCode);
    }

    [Fact]
    public async Task Rejected_requests_stay_inactive_and_cannot_be_activated_directly()
    {
        var email = NewEmail();
        await RegisterAsync(email);
        var admin = await factory.AdminAsync();
        var pending = await FindAsync(admin, email);

        // A pending account cannot be switched on without going through approval.
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PutAsJsonAsync($"/api/users/{pending.Id}/status", new SetActiveRequest(true))).StatusCode);

        var rejected = await admin.PutAsync($"/api/users/{pending.Id}/reject", null);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Equal(AccountStatus.Rejected, (await rejected.Content.ReadFromJsonAsync<UserDto>())!.AccountStatus);

        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PutAsJsonAsync($"/api/users/{pending.Id}/status", new SetActiveRequest(true))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email)).StatusCode);
    }

    [Fact]
    public async Task Registering_an_existing_email_gives_the_same_response_and_changes_nothing()
    {
        var first = await RegisterAsync(ApiFactory.AdminEmail, fullName: "Impostor");

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(RegisterResponse.Submitted, (await first.Content.ReadFromJsonAsync<RegisterResponse>())!.Message);

        var admin = await FindAsync(await factory.AdminAsync(), ApiFactory.AdminEmail);
        Assert.NotEqual("Impostor", admin.FullName);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword)).StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", Password)]
    [InlineData("valid@samplesense.test", "short")]
    [InlineData("valid@samplesense.test", "alllowercaseletters")] // long enough but fails the complexity policy
    public async Task Invalid_registrations_are_rejected(string email, string password)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(email, password)).StatusCode);
    }

    [Fact]
    public async Task Self_registration_cannot_choose_a_role()
    {
        var body = new { email = NewEmail(), fullName = "Sneaky", password = Password, role = "Admin" };
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); // unknown fields are refused
    }
}
