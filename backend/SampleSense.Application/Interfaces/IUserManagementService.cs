using SampleSense.Application.DTOs.Users;

namespace SampleSense.Application.Interfaces;

public interface IUserManagementService
{
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken);
    Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<UserDto> SetRolesAsync(Guid id, IReadOnlyList<string> roles, Guid callerId, CancellationToken cancellationToken);
    Task<UserDto> SetActiveAsync(Guid id, bool isActive, Guid callerId, CancellationToken cancellationToken);
    Task<UserDto> ApproveAsync(Guid id, string role, CancellationToken cancellationToken);
    Task<UserDto> RejectAsync(Guid id, CancellationToken cancellationToken);
    Task ResetPasswordAsync(Guid id, string newPassword, CancellationToken cancellationToken);
}
