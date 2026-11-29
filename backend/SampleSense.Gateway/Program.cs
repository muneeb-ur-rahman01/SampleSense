using System.ComponentModel.DataAnnotations;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using SampleSense.Gateway;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;

// SampleSense API gateway: the ONLY public entry point.
//   browser ──▶ gateway ──▶ ASP.NET Core API ──▶ SQL Server / Python ML service
// - forwards /api/** only; the ML service and API internals (Swagger) have no public route
// - validates the JWT at the edge (the API validates again and enforces roles)
// - rate limits, body size limit, security headers, optional CORS allow-list
// - strips client-supplied internal headers and adds the gateway secret the API requires

var builder = WebApplication.CreateBuilder(args);

var gateway = builder.Configuration.GetSection(GatewayOptions.SectionName).Get<GatewayOptions>() ?? new GatewayOptions();
var jwt = builder.Configuration.GetSection(GatewayJwtOptions.SectionName).Get<GatewayJwtOptions>() ?? new GatewayJwtOptions();
Guard.Valid(gateway, GatewayOptions.SectionName);
Guard.Valid(gateway.RateLimiting, $"{GatewayOptions.SectionName}:RateLimiting");
Guard.Valid(jwt, GatewayJwtOptions.SectionName);
if (!jwt.HasStrongKey) throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes (256 bits).");

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = gateway.MaxRequestBodyBytes;
    kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
});

// --- Authentication: validate (never issue) the API's JWTs ---------------------------------------------------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(bearer =>
{
    bearer.MapInboundClaims = false;
    bearer.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt.SigningKey)),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = "name",
        RoleClaimType = "role",
    };
});
builder.Services.AddAuthorization();

// --- Rate limiting --------------------------------------------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }
        await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many requests. Please wait and try again.")
            .ExecuteAsync(context.HttpContext);
    };

    // Signed-in users get a per-user budget; everything else is limited per client IP.
    options.AddPolicy(RateLimitPolicies.Api, http =>
    {
        var userId = http.User.Identity?.IsAuthenticated == true ? http.User.FindFirst("sub")?.Value : null;
        return userId is not null
            ? FixedWindow($"user:{userId}", gateway.RateLimiting.AuthenticatedPermitsPerMinute)
            : FixedWindow($"ip:{ClientIp(http)}", gateway.RateLimiting.AnonymousPermitsPerMinute);
    });
    options.AddPolicy(RateLimitPolicies.Login, http =>
        FixedWindow($"login:{ClientIp(http)}", gateway.RateLimiting.LoginPermitsPerMinute));
});

// --- CORS: same origin only, unless origins are explicitly allowed -----------------------------------------
if (gateway.AllowedCorsOrigins.Length > 0)
{
    builder.Services.AddCors(cors => cors.AddPolicy(CorsPolicies.Configured, policy => policy
        .WithOrigins(gateway.AllowedCorsOrigins)
        .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
        .WithHeaders("Authorization", "Content-Type")
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));
}

// --- Reverse proxy ----------------------------------------------------------------------------------------------
var routes = new[]
{
    new RouteConfig
    {
        RouteId = "login",
        ClusterId = "api",
        Order = 0,
        Match = new RouteMatch { Path = "/api/auth/login", Methods = ["POST"] },
        AuthorizationPolicy = "Anonymous",
        RateLimiterPolicy = RateLimitPolicies.Login,
        CorsPolicy = gateway.AllowedCorsOrigins.Length > 0 ? CorsPolicies.Configured : null,
    },
    new RouteConfig
    {
        RouteId = "register",
        ClusterId = "api",
        Order = 0,
        Match = new RouteMatch { Path = "/api/auth/register", Methods = ["POST"] },
        AuthorizationPolicy = "Anonymous", // creates an inactive request only; an admin must approve it
        RateLimiterPolicy = RateLimitPolicies.Login,
        CorsPolicy = gateway.AllowedCorsOrigins.Length > 0 ? CorsPolicies.Configured : null,
    },
    new RouteConfig
    {
        RouteId = "api",
        ClusterId = "api",
        Order = 1,
        Match = new RouteMatch { Path = "/api/{**rest}" },
        AuthorizationPolicy = "Default", // a valid, unexpired token is required before anything reaches the API
        RateLimiterPolicy = RateLimitPolicies.Api,
        CorsPolicy = gateway.AllowedCorsOrigins.Length > 0 ? CorsPolicies.Configured : null,
    },
};
var clusters = new[]
{
    new ClusterConfig
    {
        ClusterId = "api",
        Destinations = new Dictionary<string, DestinationConfig> { ["api"] = new() { Address = gateway.ApiBaseUrl } },
        HttpRequest = new Yarp.ReverseProxy.Forwarder.ForwarderRequestConfig { ActivityTimeout = TimeSpan.FromSeconds(100) },
    },
};

builder.Services.AddReverseProxy()
    .LoadFromMemory(routes, clusters)
    .AddTransforms(transforms =>
    {
        // Never let a client inject internal credentials or impersonate the gateway.
        transforms.AddRequestHeaderRemove(GatewayHeaders.MlApiKey);
        transforms.AddRequestHeaderRemove(GatewayHeaders.GatewaySecret);
        transforms.AddRequestHeaderRemove("Cookie"); // the API uses bearer tokens only
        transforms.AddRequestHeader(GatewayHeaders.GatewaySecret, gateway.SharedSecret, append: false);
        transforms.AddResponseHeaderRemove("Server", ResponseCondition.Always);
    });

builder.Services.AddHealthChecks();

var app = builder.Build();

if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.Use(async (context, next) =>
{
    // Reject oversized bodies early (Kestrel enforces the same limit on streamed bodies).
    if (context.Request.ContentLength > gateway.MaxRequestBodyBytes)
    {
        await Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: "Request body is too large.").ExecuteAsync(context);
        return;
    }
    await next(context);
});

// Built Angular app (production). In development `ng serve` proxies /api here instead.
PhysicalFileProvider? spaFiles = null;
if (!string.IsNullOrWhiteSpace(gateway.SpaRoot))
{
    var spaRoot = Path.GetFullPath(gateway.SpaRoot, app.Environment.ContentRootPath);
    if (!Directory.Exists(spaRoot)) throw new InvalidOperationException($"Gateway:SpaRoot '{spaRoot}' does not exist.");
    spaFiles = new PhysicalFileProvider(spaRoot);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = spaFiles });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = spaFiles });
}

app.UseRouting();
if (gateway.AllowedCorsOrigins.Length > 0) app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapReverseProxy();
if (spaFiles is not null)
{
    app.MapFallbackToFile("index.html", new StaticFileOptions { FileProvider = spaFiles }).AllowAnonymous();
}

app.Run();

static RateLimitPartition<string> FixedWindow(string key, int permitsPerMinute) =>
    RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = permitsPerMinute,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
    });

static string ClientIp(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";

namespace SampleSense.Gateway
{
    public static class RateLimitPolicies
    {
        public const string Api = "api";
        public const string Login = "login";
    }

    public static class CorsPolicies
    {
        public const string Configured = "configured";
    }

    /// <summary>Header names shared with the API (SampleSense.API.Middleware.GatewayGuardMiddleware).</summary>
    public static class GatewayHeaders
    {
        public const string GatewaySecret = "X-Gateway-Secret";
        public const string MlApiKey = "X-API-Key";
    }

    internal static class Guard
    {
        public static void Valid(object options, string section)
        {
            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true))
            {
                throw new InvalidOperationException(
                    $"Invalid '{section}' configuration: {string.Join(" ", results.Select(r => r.ErrorMessage))}");
            }
        }
    }

    /// <summary>Entry point marker for integration tests.</summary>
    public sealed class GatewayEntryPoint;
}
