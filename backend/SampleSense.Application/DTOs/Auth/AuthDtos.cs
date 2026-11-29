using System.ComponentModel.DataAnnotations;
using SampleSense.Application.Common;

namespace SampleSense.Application.DTOs.Auth;

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record CurrentUserDto(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, CurrentUserDto User);

/// <summary>
/// Self-service account request. The account is created inactive, without a role, and must be approved by an
/// administrator before it can sign in.
/// </summary>
public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, StringLength(128, MinimumLength = ValidationPatterns.PasswordMinLength)] string Password);

/// <summary>The same response is returned whether or not the email is already registered.</summary>
public sealed record RegisterResponse(string Message)
{
    public const string Submitted =
        "Your account request has been submitted. An administrator must approve it before you can sign in.";
}

public sealed record ChangePasswordRequest(
    [Required, StringLength(128)] string CurrentPassword,
    [Required, StringLength(128, MinimumLength = ValidationPatterns.PasswordMinLength)] string NewPassword);
