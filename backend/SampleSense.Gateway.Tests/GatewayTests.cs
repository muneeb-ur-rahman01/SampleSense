using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SampleSense.Gateway;

namespace SampleSense.Gateway.Tests;

/// <summary>
/// Runs the real gateway in memory in front of a small echo server that stands in for the API and reports what it
/// received, so the tests can see exactly what the gateway forwards.
/// </summary>
public class GatewayFixture : IAsyncLifetime
{
    public const string Issuer = "SampleSense.API";
    public const string Audience = "SampleSense.Client";
    public const string SigningKey = "gateway-test-signing-key-at-least-32-bytes!!";
    public const string SharedSecret = "gateway-test-shared-secret-0123456789abcdef";
    public const int MaxBodyBytes = 4096;

    private WebApplication? _echo;
    public WebApplicationFactory<GatewayEntryPoint> Gateway { get; private set; } = null!;
    public int EchoHits;

    protected virtual int LoginPermitsPerMinute => 1000;
    protected virtual int AnonymousPermitsPerMinute => 1000;

    public async Task InitializeAsync()
    {
        var echoBuilder = WebApplication.CreateSlimBuilder();
        echoBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        _echo = echoBuilder.Build();
        _echo.Map("/{**path}", (HttpContext context) =>
        {
            Interlocked.Increment(ref EchoHits);
            return Results.Json(new EchoResponse(
                context.Request.Path.Value ?? "",
                context.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase)));
        });
        await _echo.StartAsync();
        var echoUrl = _echo.Urls.First();

        Gateway = new WebApplicationFactory<GatewayEntryPoint>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Gateway:ApiBaseUrl", echoUrl);
            builder.UseSetting("Gateway:SharedSecret", SharedSecret);
            builder.UseSetting("Gateway:MaxRequestBodyBytes", MaxBodyBytes.ToString());
            builder.UseSetting("Gateway:RateLimiting:LoginPermitsPerMinute", LoginPermitsPerMinute.ToString());
            builder.UseSetting("Gateway:RateLimiting:AnonymousPermitsPerMinute", AnonymousPermitsPerMinute.ToString());
            builder.UseSetting("Gateway:RateLimiting:AuthenticatedPermitsPerMinute", "1000");
            builder.UseSetting("Jwt:Issuer", Issuer);
            builder.UseSetting("Jwt:Audience", Audience);
            builder.UseSetting("Jwt:SigningKey", SigningKey);
        });
    }

    public async Task DisposeAsync()
    {
        await Gateway.DisposeAsync();
        if (_echo is not null) await _echo.DisposeAsync();
    }

    public static string Token(string signingKey = SigningKey, string audience = Audience, DateTime? expires = null)
    {
        var now = DateTime.UtcNow;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Subject = new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString()), new Claim("role", "Admin")]),
            NotBefore = (expires ?? now.AddMinutes(30)).AddHours(-1),
            IssuedAt = (expires ?? now.AddMinutes(30)).AddHours(-1),
            Expires = expires ?? now.AddMinutes(30),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256),
        });
    }

    public HttpClient Client(string? token = null)
    {
        var client = Gateway.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (token is not null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public sealed record EchoResponse(string Path, Dictionary<string, string> Headers);

public class GatewayTests(GatewayFixture fixture) : IClassFixture<GatewayFixture>
{
    [Fact]
    public async Task Api_requests_without_a_valid_token_never_reach_the_api()
    {
        var before = fixture.EchoHits;
        var invalidTokens = new string?[]
        {
            null,
            "not-a-jwt",
            GatewayFixture.Token(signingKey: "some-other-signing-key-that-is-32-bytes-long"),
            GatewayFixture.Token(audience: "someone-else"),
            GatewayFixture.Token(expires: DateTime.UtcNow.AddMinutes(-5)),
        };

        foreach (var token in invalidTokens)
        {
            var response = await fixture.Client(token).GetAsync("/api/specimens");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        Assert.Equal(before, fixture.EchoHits);
    }

    [Fact]
    public async Task Valid_requests_are_forwarded_with_the_gateway_secret_and_without_client_supplied_internal_headers()
    {
        var client = fixture.Client(GatewayFixture.Token());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/specimens?page=1");
        request.Headers.Add("X-API-Key", "browser-supplied-ml-key");
        request.Headers.Add("X-Gateway-Secret", "browser-supplied-secret");
        request.Headers.Add("Cookie", "session=abc");

        var response = await client.SendAsync(request);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/api/specimens", echo!.Path);
        Assert.Equal(GatewayFixture.SharedSecret, echo.Headers["X-Gateway-Secret"]);
        Assert.False(echo.Headers.ContainsKey("X-API-Key"));
        Assert.False(echo.Headers.ContainsKey("Cookie"));
        Assert.StartsWith("Bearer ", echo.Headers["Authorization"]); // the API validates the token again
    }

    [Fact]
    public async Task Login_and_registration_are_the_only_anonymous_api_routes()
    {
        var login = await fixture.Client().PostAsJsonAsync("/api/auth/login", new { email = "a@b.c", password = "x" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode); // forwarded to the API (here: the echo server)

        var register = await fixture.Client().PostAsJsonAsync("/api/auth/register", new { email = "a@b.c" });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var otherAuth = await fixture.Client().PostAsJsonAsync("/api/auth/change-password", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, otherAuth.StatusCode);
    }

    [Theory]
    [InlineData("/predict")]
    [InlineData("/model-info")]
    [InlineData("/ml/predict")]
    [InlineData("/swagger/index.html")]
    [InlineData("/swagger/v1/swagger.json")]
    public async Task Internal_services_have_no_public_route(string path)
    {
        var response = await fixture.Client(GatewayFixture.Token()).GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Oversized_bodies_are_rejected()
    {
        var body = new StringContent(new string('x', GatewayFixture.MaxBodyBytes + 1), Encoding.UTF8, "application/json");
        var response = await fixture.Client(GatewayFixture.Token()).PostAsync("/api/patients", body);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Responses_carry_security_headers_and_api_data_is_not_cached()
    {
        foreach (var token in new[] { null, GatewayFixture.Token() })
        {
            var response = await fixture.Client(token).GetAsync("/api/specimens");
            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.False(response.Headers.Contains("Server"));
        }
    }

    [Fact]
    public async Task Health_is_public()
    {
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client().GetAsync("/health")).StatusCode);
    }
}

public sealed class RateLimitedGatewayFixture : GatewayFixture
{
    protected override int LoginPermitsPerMinute => 3;
    protected override int AnonymousPermitsPerMinute => 5;
}

public class GatewayRateLimitTests(RateLimitedGatewayFixture fixture) : IClassFixture<RateLimitedGatewayFixture>
{
    [Fact]
    public async Task Login_attempts_are_limited_per_client()
    {
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
        {
            statuses.Add((await fixture.Client().PostAsJsonAsync("/api/auth/login", new { email = "a@b.c", password = "x" })).StatusCode);
        }

        Assert.Equal(3, statuses.Count(s => s == HttpStatusCode.OK));
        Assert.Equal(3, statuses.Count(s => s == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task Anonymous_api_traffic_is_limited_per_client()
    {
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 8; i++) statuses.Add((await fixture.Client().GetAsync("/api/specimens")).StatusCode);

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }
}
