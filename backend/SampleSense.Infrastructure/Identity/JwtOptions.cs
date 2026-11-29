using System.ComponentModel.DataAnnotations;

namespace SampleSense.Infrastructure.Identity;

/// <summary>
/// Bound from the "Jwt" configuration section.
/// SigningKey is a secret: keep it in user-secrets (development) or environment variables / a vault (production),
/// never in appsettings.json.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; init; } = string.Empty;
    [Required] public string Audience { get; init; } = string.Empty;
    [Required] public string SigningKey { get; init; } = string.Empty;

    [Range(5, 480)] public int ExpiryMinutes { get; init; } = 60;
}
