using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SampleSense.Application.Common;

namespace SampleSense.Infrastructure.Identity;

/// <summary>
/// Idempotent seeding of the application roles and (optionally) the first administrator.
/// The administrator is created only if Seed:AdminEmail and Seed:AdminPassword are configured
/// (user-secrets / environment variables) and that user does not exist yet. The password is never logged.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                ThrowIfFailed(await roleManager.CreateAsync(new ApplicationRole(roleName)), $"create role {roleName}");
                logger.LogInformation("Created role {Role}", roleName);
            }
        }

        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            if ((await userManager.GetUsersInRoleAsync(AppRoles.Admin)).Count == 0)
            {
                logger.LogWarning("No administrator exists and Seed:AdminEmail / Seed:AdminPassword are not configured.");
            }
            return;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = configuration["Seed:AdminFullName"] ?? "System Administrator",
            EmailConfirmed = true,
            IsActive = true,
        };

        ThrowIfFailed(await userManager.CreateAsync(admin, password), "create administrator");
        ThrowIfFailed(await userManager.AddToRoleAsync(admin, AppRoles.Admin), "assign Admin role");
        logger.LogInformation("Created administrator account {Email}", email);
    }

    private static void ThrowIfFailed(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity seeding failed to {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }
}
