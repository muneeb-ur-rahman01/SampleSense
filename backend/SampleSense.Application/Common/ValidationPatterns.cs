namespace SampleSense.Application.Common;

/// <summary>Shared input formats for request validation.</summary>
public static class ValidationPatterns
{
    /// <summary>Identifiers such as specimen, order and patient codes: letters, digits, '_', '-', '.'.</summary>
    public const string Code = @"^[A-Za-z0-9][A-Za-z0-9_.\-]*$";
    public const string CodeMessage = "Use letters, digits, '_', '-' or '.' only.";

    /// <summary>Matches the Identity password policy (the full policy is still enforced by Identity).</summary>
    public const int PasswordMinLength = 12;
}
