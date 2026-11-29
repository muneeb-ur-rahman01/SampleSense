using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SampleSense.API.Middleware;
using SampleSense.Application.DTOs.Auth;

namespace SampleSense.Tests.IntegrationTests;

/// <summary>Protected endpoints, input validation and response headers.</summary>
public partial class SecurityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The only endpoints reachable without signing in. Adding one must be a deliberate change here.</summary>
    private static readonly string[] AnonymousEndpoints = ["POST api/auth/login", "POST api/auth/register", "GET health"];

    private IReadOnlyList<RouteEndpoint> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

    private static string Methods(RouteEndpoint endpoint) =>
        string.Join(",", endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"]);

    [Fact]
    public void Only_login_registration_and_health_allow_anonymous_access()
    {
        var anonymous = Endpoints()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => $"{Methods(e)} {e.RoutePattern.RawText!.TrimStart('/')}")
            .Order()
            .ToArray();

        Assert.Equal(AnonymousEndpoints.Order(), anonymous);
    }

    [Fact]
    public async Task Every_other_endpoint_rejects_requests_without_a_token()
    {
        var client = factory.CreateClient();
        var failures = new List<string>();

        foreach (var endpoint in Endpoints().Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null))
        {
            var path = "/" + RouteParameter().Replace(endpoint.RoutePattern.RawText!.TrimStart('/'), "1");
            foreach (var method in Methods(endpoint).Split(','))
            {
                using var request = new HttpRequestMessage(new HttpMethod(method), path);
                if (method is not "GET" and not "DELETE")
                {
                    request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                }
                var response = await client.SendAsync(request);
                if (response.StatusCode != HttpStatusCode.Unauthorized) failures.Add($"{method} {path} -> {(int)response.StatusCode}");
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public async Task Forged_and_tampered_tokens_are_rejected()
    {
        var login = await (await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.AdminEmail, ApiFactory.AdminPassword))).Content.ReadFromJsonAsync<LoginResponse>();
        var parts = login!.AccessToken.Split('.');

        // Same header and payload, signature removed ("alg: none" style) and payload altered with the old signature.
        var unsigned = $"{parts[0]}.{parts[1]}.";
        var tampered = $"{parts[0]}.{parts[1]}x.{parts[2]}";

        foreach (var token in new[] { unsigned, tampered, "not-a-jwt" })
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        }
    }

    [Theory]
    [InlineData("""{"patientCode":"P-SEC-1","sex":"Male","isAdmin":true}""")] // unknown field
    [InlineData("""{"patientCode":"P-SEC-2","sex":1}""")]                    // enum as a number
    [InlineData("""{"patientCode":"P-SEC-3","sex":"Robot"}""")]              // undefined enum name
    [InlineData("""{"patientCode":"","sex":"Male"}""")]                      // empty required value
    [InlineData("""{"patientCode":"P SEC <script>","sex":"Male"}""")]       // characters outside the code format
    public async Task Invalid_request_bodies_are_rejected(string body)
    {
        var admin = await factory.AdminAsync();
        var response = await admin.PostAsync("/api/patients", new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/specimens?hemolysisStatus=99")]
    [InlineData("/api/specimens?pageSize=5000")]
    [InlineData("/api/predictions?status=Bogus")]
    public async Task Invalid_query_values_are_rejected(string url)
    {
        var admin = await factory.AdminAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Api_responses_are_not_cached_and_carry_security_headers()
    {
        var admin = await factory.AdminAsync();
        var response = await admin.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.False(response.Headers.Contains("Server"));
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();
}

/// <summary>API configured as in production: it only accepts requests forwarded by the gateway.</summary>
public sealed class GatewayOnlyApiFactory : ApiFactory
{
    protected override bool RequireGatewaySecret => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimiting:LoginPermitsPerMinute", "3");
        builder.UseSetting("https_port", "7443"); // as when Visual Studio runs the API with its https profile
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add(GatewayTrustOptions.HeaderName, GatewaySecret);
    }
}

public class GatewayTrustAndRateLimitTests(GatewayOnlyApiFactory factory) : IClassFixture<GatewayOnlyApiFactory>
{
    [Fact]
    public async Task Requests_that_bypass_the_gateway_are_refused()
    {
        var direct = factory.CreateClient();
        direct.DefaultRequestHeaders.Remove(GatewayTrustOptions.HeaderName);
        Assert.Equal(HttpStatusCode.Forbidden, (await direct.GetAsync("/api/auth/me")).StatusCode);

        direct.DefaultRequestHeaders.Add(GatewayTrustOptions.HeaderName, "wrong-secret");
        Assert.Equal(HttpStatusCode.Forbidden, (await direct.GetAsync("/api/auth/me")).StatusCode);

        // Health probes work without the secret; requests with the secret still need a token.
        var probe = factory.CreateClient();
        probe.DefaultRequestHeaders.Remove(GatewayTrustOptions.HeaderName);
        Assert.Equal(HttpStatusCode.OK, (await probe.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Forwarded_http_requests_are_not_redirected_away_from_the_gateway()
    {
        // The gateway forwards over http with X-Forwarded-Proto. A redirect here would send the browser to the API
        // directly, where it has no gateway secret (403) - the "API cannot be reached" bug.
        // ConfigureClient already adds the gateway secret header.
        var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        // /api/auth/me is used instead of login so this test does not share the small login rate-limit budget.
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("X-Forwarded-Proto", "http");
        request.Headers.Add("X-Forwarded-For", "127.0.0.1");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); // handled by the API, not redirected (307)
    }

    [Fact]
    public async Task Repeated_login_attempts_are_rate_limited()
    {
        var client = factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@samplesense.test", "Wrong-Passw0rd!"));
            statuses.Add(response.StatusCode);
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
        Assert.DoesNotContain(HttpStatusCode.OK, statuses);
    }
}
