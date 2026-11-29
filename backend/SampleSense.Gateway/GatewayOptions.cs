using System.ComponentModel.DataAnnotations;
using System.Text;

namespace SampleSense.Gateway;

/// <summary>Settings for the public entry point. Secrets come from user-secrets or environment variables.</summary>
public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    /// <summary>Internal address of the ASP.NET Core API. It must not be reachable from the internet.</summary>
    [Required, Url] public string ApiBaseUrl { get; set; } = string.Empty;

    /// <summary>Sent to the API on every forwarded request so the API can refuse traffic that bypassed the gateway.</summary>
    [Required, MinLength(32)] public string SharedSecret { get; set; } = string.Empty;

    /// <summary>Largest accepted request body. The API needs only small JSON bodies.</summary>
    [Range(1024, 10 * 1024 * 1024)] public long MaxRequestBodyBytes { get; set; } = 1024 * 1024;

    /// <summary>Folder with the built Angular app (dist/samplesense-ui/browser). Empty: the gateway serves only /api.</summary>
    public string? SpaRoot { get; set; }

    /// <summary>Extra browser origins allowed to call /api. Empty (default) = same origin only.</summary>
    public string[] AllowedCorsOrigins { get; set; } = [];

    public GatewayRateLimitOptions RateLimiting { get; set; } = new();
}

public sealed class GatewayRateLimitOptions
{
    /// <summary>Requests per minute per client IP for anonymous traffic (login page, static files are not counted).</summary>
    [Range(1, 100_000)] public int AnonymousPermitsPerMinute { get; set; } = 60;

    /// <summary>Requests per minute per signed-in user.</summary>
    [Range(1, 100_000)] public int AuthenticatedPermitsPerMinute { get; set; } = 300;

    /// <summary>Login attempts per minute per client IP.</summary>
    [Range(1, 100_000)] public int LoginPermitsPerMinute { get; set; } = 10;
}

/// <summary>Must match the API's Jwt settings; the gateway only validates tokens, it never issues them.</summary>
public sealed class GatewayJwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; set; } = string.Empty;
    [Required] public string Audience { get; set; } = string.Empty;
    [Required] public string SigningKey { get; set; } = string.Empty;

    public bool HasStrongKey => Encoding.UTF8.GetByteCount(SigningKey) >= 32;
}
