using System.ComponentModel.DataAnnotations;
using SampleSense.Application.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Application.DTOs.Users;

public sealed record UserDto(
    Guid Id, string Email, string FullName, bool IsActive, AccountStatus AccountStatus, IReadOnlyList<string> Roles, DateTime CreatedAt);

public sealed record CreateUserRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, StringLength(128, MinimumLength = ValidationPatterns.PasswordMinLength)] string Password,
    [Required, StringLength(50)] string Role);

public sealed record UpdateUserRolesRequest([Required, MinLength(1), MaxLength(10)] IReadOnlyList<string> Roles);

/// <summary>Approve a self-registered account: assigns the role and activates it.</summary>
public sealed record ApproveUserRequest([Required, StringLength(50)] string Role);

/// <summary>Administrator reset of another user's password (no email service is configured).</summary>
public sealed record ResetPasswordRequest([Required, StringLength(128, MinimumLength = ValidationPatterns.PasswordMinLength)] string NewPassword);
