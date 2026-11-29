using Microsoft.AspNetCore.Identity;
using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Infrastructure.Identity;

/// <summary>Application staff user (ASP.NET Core Identity, Guid key).</summary>
public class ApplicationUser : IdentityUser<Guid>, IAuditable
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>Approved for accounts created by an administrator; PendingApproval after self-registration.</summary>
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Approved;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() { }
    public ApplicationRole(string roleName) : base(roleName) { }
}
