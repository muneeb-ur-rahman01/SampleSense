using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using SampleSense.API.Controllers;
using SampleSense.API.Extensions;
using SampleSense.Application.Interfaces;
using SampleSense.API.Middleware;
using SampleSense.Application.Common;
using SampleSense.Infrastructure;
using SampleSense.Infrastructure.Identity;
using SampleSense.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure: SQL Server (EF Core), ASP.NET Core Identity, JWT bearer authentication, services.
builder.Services.AddInfrastructure(builder.Configuration);

// Authorization: every endpoint requires a signed-in user WITH at least one role unless marked [AllowAnonymous].
// Accounts without a role (e.g. self-registered requests) can therefore never read data.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole(AppRoles.All).Build())
    .AddPolicy(AppPolicies.AdminOnly, policy => policy.RequireRole(AppRoles.Admin))
    .AddPolicy(AppPolicies.LabStaff, policy => policy.RequireRole(AppPolicies.LabStaffRoles))
    .AddPolicy(AppPolicies.OutcomeVerifiers, policy => policy.RequireRole(AppPolicies.OutcomeVerifierRoles))
    .AddPolicy(AppPolicies.Managers, policy => policy.RequireRole(AppPolicies.OutcomeVerifierRoles));

// Current user for audit logging.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

// Errors are returned as RFC 7807 ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Validation: DataAnnotations on every request DTO ([ApiController] returns 400 automatically), plus strict JSON
// (unknown fields, numeric enum values and deeply nested bodies are rejected) and defined-enum checks.
builder.Services.AddControllers().AddStrictInputValidation();

// Gateway trust, forwarded headers, body size limit and rate limiting (global + per-endpoint policies).
builder.AddApiSecurity();

// Swagger / OpenAPI with a JWT "Authorize" button.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SampleSense API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the accessToken returned by POST /api/auth/login.",
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        },
    });
});

// Health check that verifies the API can reach the database.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

var app = builder.Build();

// GlobalExceptionHandler logs unexpected (500) errors itself; the middleware's own duplicate log, which would also
// report expected 400/404/409 outcomes as errors, is silenced in appsettings.json (ExceptionHandlerMiddleware: None).
app.UseExceptionHandler();
app.UseApiSecurityHeaders(); // forwarded headers, security headers, refuse requests that bypassed the gateway

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// No HTTPS redirection or HSTS here: the API is internal and only reached through the gateway, which handles both
// for browsers. Redirecting here would send the browser straight to the API (bypassing the gateway and its secret).
app.UseAuthentication();
app.UseRateLimiter(); // after authentication so limits are per user
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

// Roles are always ensured; the first admin is created only when Seed:* settings are provided.
await IdentitySeeder.SeedAsync(app.Services);

app.Run();

// Exposed for integration tests (WebApplicationFactory<Program>).
public partial class Program;
