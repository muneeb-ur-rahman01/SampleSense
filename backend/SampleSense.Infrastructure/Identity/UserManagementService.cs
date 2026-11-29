using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SampleSense.Application.Common;
using SampleSense.Application.Common.Exceptions;
using SampleSense.Application.DTOs.Users;
using SampleSense.Application.Interfaces;
using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Infrastructure.Identity;

public sealed class UserManagementService(UserManager<ApplicationUser> userManager, AppDbContext db)
    : IUserManagementService
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync(cancellationToken);

        var rolesByUser = (await (
                from userRole in db.UserRoles
                join role in db.Roles on userRole.RoleId equals role.Id
                select new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken))
            .ToLookup(x => x.UserId, x => x.Name!);

        return users.Select(u => ToDto(u, rolesByUser[u.Id])).ToList();
    }

    public async Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id);
        return ToDto(user, await userManager.GetRolesAsync(user));
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        EnsureValidRoles([request.Role]);

        var email = request.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new ConflictException($"A user with email '{email}' already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            EmailConfirmed = true, // accounts are created by an administrator
            IsActive = true,
            AccountStatus = AccountStatus.Approved,
        };

        EnsureSucceeded(await userManager.CreateAsync(user, request.Password), "Password");
        EnsureSucceeded(await userManager.AddToRoleAsync(user, request.Role), "Role");

        return ToDto(user, [request.Role]);
    }

    public async Task<UserDto> SetRolesAsync(Guid id, IReadOnlyList<string> roles, Guid callerId, CancellationToken cancellationToken)
    {
        var requested = roles.Distinct(StringComparer.Ordinal).ToList();
        EnsureValidRoles(requested);

        if (id == callerId && !requested.Contains(AppRoles.Admin))
        {
            throw new DomainRuleException("You cannot remove your own Admin role.");
        }

        var user = await FindAsync(id);
        var current = await userManager.GetRolesAsync(user);

        EnsureSucceeded(await userManager.RemoveFromRolesAsync(user, current.Except(requested)), "Roles");
        EnsureSucceeded(await userManager.AddToRolesAsync(user, requested.Except(current)), "Roles");

        return ToDto(user, requested);
    }

    public async Task<UserDto> SetActiveAsync(Guid id, bool isActive, Guid callerId, CancellationToken cancellationToken)
    {
        if (id == callerId && !isActive)
        {
            throw new DomainRuleException("You cannot deactivate your own account.");
        }

        var user = await FindAsync(id);
        if (isActive && user.AccountStatus != AccountStatus.Approved)
        {
            throw new DomainRuleException("This account has not been approved. Use Approve to assign a role and activate it.");
        }
        if (isActive && (await userManager.GetRolesAsync(user)).Count == 0)
        {
            throw new DomainRuleException("Assign a role before activating this account.");
        }
        user.IsActive = isActive;
        EnsureSucceeded(await userManager.UpdateAsync(user), "IsActive");

        return ToDto(user, await userManager.GetRolesAsync(user));
    }

    public async Task<UserDto> ApproveAsync(Guid id, string role, CancellationToken cancellationToken)
    {
        EnsureValidRoles([role]);
        var user = await FindAsync(id);
        if (user.AccountStatus == AccountStatus.Approved)
        {
            throw new ConflictException("This account is already approved.");
        }

        var current = await userManager.GetRolesAsync(user);
        EnsureSucceeded(await userManager.RemoveFromRolesAsync(user, current), "Role");
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role), "Role");

        user.AccountStatus = AccountStatus.Approved;
        user.IsActive = true;
        user.EmailConfirmed = true; // confirmed by the approving administrator
        EnsureSucceeded(await userManager.UpdateAsync(user), "AccountStatus");

        return ToDto(user, [role]);
    }

    /// <summary>Rejected requests are kept (inactive, no role) so the audit trail stays complete.</summary>
    public async Task<UserDto> RejectAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id);
        if (user.AccountStatus != AccountStatus.PendingApproval)
        {
            throw new ConflictException("Only pending account requests can be rejected.");
        }

        user.AccountStatus = AccountStatus.Rejected;
        user.IsActive = false;
        EnsureSucceeded(await userManager.UpdateAsync(user), "AccountStatus");

        return ToDto(user, await userManager.GetRolesAsync(user));
    }

    /// <summary>Administrator password reset. Also clears any lockout so the user can sign in again.</summary>
    public async Task ResetPasswordAsync(Guid id, string newPassword, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id);
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        EnsureSucceeded(await userManager.ResetPasswordAsync(user, token, newPassword), "NewPassword");
        EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, null), "NewPassword");
        EnsureSucceeded(await userManager.ResetAccessFailedCountAsync(user), "NewPassword");
    }

    private async Task<ApplicationUser> FindAsync(Guid id) =>
        await userManager.FindByIdAsync(id.ToString()) ?? throw NotFoundException.For("User", id);

    private static void EnsureValidRoles(IEnumerable<string> roles)
    {
        var invalid = roles.Where(r => !AppRoles.IsValid(r)).ToList();
        if (invalid.Count > 0)
        {
            throw new RequestValidationException("Roles",
                $"Unknown role(s): {string.Join(", ", invalid)}. Allowed: {string.Join(", ", AppRoles.All)}.");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string field)
    {
        if (!result.Succeeded)
        {
            throw new RequestValidationException(field, result.Errors.Select(e => e.Description).ToArray());
        }
    }

    private static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FullName, user.IsActive, user.AccountStatus, roles.Order().ToList(), user.CreatedAt);
}
