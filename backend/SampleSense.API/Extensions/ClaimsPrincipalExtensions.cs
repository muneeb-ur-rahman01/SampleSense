using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace SampleSense.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The authenticated user's id from the JWT "sub" claim.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException("Authenticated user has no valid 'sub' claim.");
    }
}
