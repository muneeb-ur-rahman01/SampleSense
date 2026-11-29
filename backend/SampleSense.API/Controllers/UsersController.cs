using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SampleSense.API.Extensions;
using SampleSense.Application.Common;
using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Users;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Controllers;

/// <summary>Staff account and role management (Admin only).</summary>
[ApiController]
[Route("api/users")]
[Authorize(Policy = AppPolicies.AdminOnly)]
[Produces("application/json")]
public sealed class UsersController(IUserManagementService users) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<UserDto>> List(CancellationToken ct) => users.ListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<UserDto> Get(Guid id, CancellationToken ct) => users.GetAsync(id, ct);

    /// <summary>The roles that can be assigned.</summary>
    [HttpGet("/api/roles")]
    public IReadOnlyList<string> Roles() => AppRoles.All;

    [HttpPost]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPut("{id:guid}/roles")]
    public Task<UserDto> SetRoles(Guid id, UpdateUserRolesRequest request, CancellationToken ct) =>
        users.SetRolesAsync(id, request.Roles, User.GetUserId(), ct);

    /// <summary>Reset a user's password (also clears lockout). No email service is configured.</summary>
    [HttpPut("{id:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordRequest request, CancellationToken ct)
    {
        await users.ResetPasswordAsync(id, request.NewPassword, ct);
        return NoContent();
    }

    /// <summary>Approve a pending account request: assigns the role and activates the account.</summary>
    [HttpPut("{id:guid}/approve")]
    public Task<UserDto> Approve(Guid id, ApproveUserRequest request, CancellationToken ct) =>
        users.ApproveAsync(id, request.Role, ct);

    /// <summary>Reject a pending account request. The record is kept, inactive, for the audit trail.</summary>
    [HttpPut("{id:guid}/reject")]
    public Task<UserDto> Reject(Guid id, CancellationToken ct) => users.RejectAsync(id, ct);

    [HttpPut("{id:guid}/status")]
    public Task<UserDto> SetStatus(Guid id, SetActiveRequest request, CancellationToken ct) =>
        users.SetActiveAsync(id, request.IsActive!.Value, User.GetUserId(), ct);
}
