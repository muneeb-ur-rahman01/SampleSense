using System.Net;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using SampleSense.API.Middleware;
using SampleSense.API.Validation;

namespace SampleSense.API.Extensions;

/// <summary>Rate limits for the API. The gateway applies the primary per-user limits; these are a second line.</summary>
public sealed class ApiRateLimitOptions
{
    public const string SectionName = "RateLimiting";

    public int LoginPermitsPerMinute { get; set; } = 10;
    public int PermitsPerMinute { get; set; } = 600;
    public int PredictionPermitsPerMinute { get; set; } = 20;
    public int ImportPermitsPerHour { get; set; } = 5;
}

public static class RateLimitPolicies
{
    /// <summary>Login and password change: per client IP (guards against password guessing).</summary>
    public const string Credentials = "credentials";

    /// <summary>Requests that call the Python ML service.</summary>
    public const string MlPrediction = "ml-prediction";

    /// <summary>Full dataset import (minutes of database work).</summary>
    public const string DatasetImport = "dataset-import";
}

public static class SecurityExtensions
{
    public const long MaxRequestBodyBytes = 1024 * 1024;

    public static WebApplicationBuilder AddApiSecurity(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = MaxRequestBodyBytes;
        });

        builder.Services.AddOptions<GatewayTrustOptions>()
            .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // The gateway forwards the real client IP; only trust it from configured proxies (loopback by default).
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            foreach (var proxy in builder.Configuration.GetSection("Gateway:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }
        });

        AddRateLimiting(builder);
        return builder;
    }

    /// <summary>Strict request parsing and validation for MVC controllers.</summary>
    public static IMvcBuilder AddStrictInputValidation(this IMvcBuilder mvc) => mvc
        .AddMvcOptions(options => options.ModelValidatorProviders.Add(new DefinedEnumValidatorProvider()))
        .AddJsonOptions(options =>
        {
            var json = options.JsonSerializerOptions;
            json.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)); // names only, e.g. "Male"
            json.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;           // unknown fields -> 400
            json.MaxDepth = 32;
        });

    private static void AddRateLimiting(WebApplicationBuilder builder)
    {
        var limits = builder.Configuration.GetSection(ApiRateLimitOptions.SectionName).Get<ApiRateLimitOptions>()
                     ?? new ApiRateLimitOptions();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                }
                await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests,
                        title: "Too many requests. Please wait and try again.")
                    .ExecuteAsync(context.HttpContext);
            };

            // Every request counts against the caller's overall budget.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                Window(CallerKey(http), limits.PermitsPerMinute, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RateLimitPolicies.Credentials, http =>
                Window($"ip:{http.Connection.RemoteIpAddress}", limits.LoginPermitsPerMinute, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.MlPrediction, http =>
                Window(CallerKey(http), limits.PredictionPermitsPerMinute, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.DatasetImport, http =>
                Window(CallerKey(http), limits.ImportPermitsPerHour, TimeSpan.FromHours(1)));
        });
    }

    /// <summary>
    /// Order matters: forwarded headers first (real client IP), the gateway check before any work is done, and
    /// authentication before rate limiting so signed-in users are limited per user rather than per IP.
    /// </summary>
    public static WebApplication UseApiSecurityHeaders(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                if (context.Request.Path.StartsWithSegments("/api")) headers.CacheControl = "no-store";
                return Task.CompletedTask;
            });
            await next(context);
        });
        app.UseMiddleware<GatewayGuardMiddleware>();
        return app;
    }

    private static string CallerKey(HttpContext http) =>
        http.User.Identity?.IsAuthenticated == true && http.User.FindFirst("sub")?.Value is { } userId
            ? $"user:{userId}"
            : $"ip:{http.Connection.RemoteIpAddress}";

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });
}
