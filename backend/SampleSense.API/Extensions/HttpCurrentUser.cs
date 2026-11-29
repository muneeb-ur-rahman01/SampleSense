using System.Diagnostics;
using Microsoft.IdentityModel.JsonWebTokens;
using SampleSense.Application.Interfaces;

namespace SampleSense.API.Extensions;

/// <summary>Current user and correlation id from the HTTP request (used by audit logging).</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : null;

    /// <summary>Same trace id that appears in ProblemDetails error responses.</summary>
    public string? CorrelationId => Activity.Current?.TraceId.ToString() ?? accessor.HttpContext?.TraceIdentifier;
}
