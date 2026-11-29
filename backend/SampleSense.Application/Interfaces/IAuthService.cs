using SampleSense.Application.DTOs.Auth;

namespace SampleSense.Application.Interfaces;

public interface IAuthService
{
    /// <summary>Returns a token, or null when the credentials are invalid, the user is inactive or locked out.</summary>
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    /// <summary>Creates a pending, inactive account without a role. Never reveals whether the email already exists.</summary>
    Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);

    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
}
