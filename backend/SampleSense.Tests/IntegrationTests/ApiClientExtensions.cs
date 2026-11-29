using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SampleSense.Application.DTOs.Auth;
using SampleSense.Application.DTOs.MasterData;
using SampleSense.Application.DTOs.Users;

namespace SampleSense.Tests.IntegrationTests;

internal static class ApiClientExtensions
{
    public const string StaffPassword = "Staff-Passw0rd!";

    public static async Task<HttpClient> ClientForAsync(this ApiFactory factory, string email, string password)
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    public static Task<HttpClient> AdminAsync(this ApiFactory factory) =>
        factory.ClientForAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

    /// <summary>Creates a staff account with the role and returns a signed-in client for it.</summary>
    public static async Task<HttpClient> ClientWithRoleAsync(this ApiFactory factory, string role)
    {
        var admin = await factory.AdminAsync();
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@samplesense.test";
        var created = await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, $"Test {role}", StaffPassword, role));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return await factory.ClientForAsync(email, StaffPassword);
    }

    public static async Task<int> CreateLookupAsync(this HttpClient admin, string type, string name)
    {
        var response = await admin.PostAsJsonAsync($"/api/master-data/{type}", new SaveLookupItemRequest(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LookupItemDto>())!.Id;
    }
}
