using Microsoft.AspNetCore.Identity;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Auth;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Enums;

namespace SampleSense.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    JwtTokenGenerator tokenGenerator,
    IAuditLogService audit) : IAuthService
{
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());

        // The same null result for every failure, so callers cannot tell which part was wrong.
        if (user is null)
        {
            await audit.WriteEventAsync("LoginFailed", "User", null, null, new { reason = "UnknownAccount" }, cancellationToken);
            return null;
        }
        if (!user.IsActive || await userManager.IsLockedOutAsync(user))
        {
            await audit.WriteEventAsync("LoginFailed", "User", user.Id.ToString(), user.Id,
                new { reason = user.IsActive ? "LockedOut" : "Inactive" }, cancellationToken);
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user); // counts toward lockout
            var lockedNow = await userManager.IsLockedOutAsync(user);
            await audit.WriteEventAsync(lockedNow ? "LockedOut" : "LoginFailed", "User", user.Id.ToString(), user.Id,
                new { reason = "WrongPassword" }, cancellationToken);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var (token, expiresAt) = tokenGenerator.Create(user, roles);
        await audit.WriteEventAsync("Login", "User", user.Id.ToString(), user.Id, null, cancellationToken);

        return new LoginResponse(token, expiresAt, ToDto(user, roles));
    }

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            EmailConfirmed = false,
            IsActive = false,
            AccountStatus = AccountStatus.PendingApproval,
        };

        // Password rules are checked first, so the response never depends on whether the email exists.
        var passwordErrors = new List<IdentityError>();
        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, user, request.Password);
            passwordErrors.AddRange(result.Errors);
        }
        if (passwordErrors.Count > 0)
        {
            throw new RequestValidationException("Password", passwordErrors.Select(e => e.Description).ToArray());
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Same outcome for the caller as a new request; the attempt is recorded for administrators.
            await audit.WriteEventAsync("RegistrationDuplicate", "User", existing.Id.ToString(), null, null, cancellationToken);
            return;
        }

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            // A concurrent request for the same email is treated like an existing account.
            if (created.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                return;
            }
            throw new RequestValidationException("Email", created.Errors.Select(e => e.Description).ToArray());
        }

        await audit.WriteEventAsync("RegistrationRequested", "User", user.Id.ToString(), null, null, cancellationToken);
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw NotFoundException.For("User", userId);

        return ToDto(user, await userManager.GetRolesAsync(user));
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString()) ?? throw NotFoundException.For("User", userId);
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (result.Succeeded) return;

        if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
            throw new RequestValidationException("CurrentPassword", "The current password is incorrect.");
        throw new RequestValidationException("NewPassword", result.Errors.Select(e => e.Description).ToArray());
    }

    private static CurrentUserDto ToDto(ApplicationUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FullName, roles.Order().ToList());
}
