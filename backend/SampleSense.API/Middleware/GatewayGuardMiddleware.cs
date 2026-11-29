using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace SampleSense.API.Middleware;

/// <summary>Settings shared with SampleSense.Gateway.</summary>
public sealed class GatewayTrustOptions : IValidatableObject
{
    public const string SectionName = "Gateway";
    public const string HeaderName = "X-Gateway-Secret";

    /// <summary>true (production default): requests that did not pass through the gateway are refused.</summary>
    public bool RequireGatewaySecret { get; set; } = true;

    /// <summary>Same value as Gateway:SharedSecret in the gateway. Kept in user-secrets / environment variables.</summary>
    public string? SharedSecret { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RequireGatewaySecret && Encoding.UTF8.GetByteCount(SharedSecret ?? string.Empty) < 32)
        {
            yield return new ValidationResult(
                "Gateway:SharedSecret (at least 32 bytes) is required while Gateway:RequireGatewaySecret is true.");
        }
    }
}

/// <summary>
/// Refuses requests that bypassed the API gateway, so rate limits, size limits and edge authentication cannot be
/// skipped by calling the API port directly. /health stays reachable for container health probes.
/// </summary>
public sealed class GatewayGuardMiddleware(RequestDelegate next, IOptions<GatewayTrustOptions> options)
{
    private readonly byte[]? _secret = options.Value.RequireGatewaySecret
        ? Encoding.UTF8.GetBytes(options.Value.SharedSecret!)
        : null;

    public async Task InvokeAsync(HttpContext context)
    {
        if (_secret is null || context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var supplied = context.Request.Headers[GatewayTrustOptions.HeaderName].ToString();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(supplied), _secret))
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Direct access to the API is not allowed. Use the SampleSense gateway.")
                .ExecuteAsync(context);
            return;
        }

        // The secret is only for this hop; never let it reach logs or downstream code.
        context.Request.Headers.Remove(GatewayTrustOptions.HeaderName);
        await next(context);
    }
}
