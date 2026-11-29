using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SampleSense.Application.Interfaces;
using SampleSense.Infrastructure.DataImport;
using SampleSense.Infrastructure.Identity;
using SampleSense.Infrastructure.ML;
using SampleSense.Infrastructure.Persistence;
using SampleSense.Infrastructure.Persistence.Interceptors;
using SampleSense.Infrastructure.Services;

namespace SampleSense.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "SampleSenseDb";

    /// <summary>Registers persistence, identity, JWT, the ML client and all application services.
    /// The host must also register <see cref="ICurrentUser"/>.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddPersistence(services, configuration);
        AddIdentityAndJwt(services, configuration);
        AddMachineLearning(services, configuration);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IThresholdService, ThresholdService>();
        services.AddScoped<IRedrawCostService, RedrawCostService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<ICollectorService, CollectorService>();
        services.AddScoped<ISpecimenService, SpecimenService>();
        services.AddScoped<IHemolysisService, HemolysisService>();
        services.AddScoped<IPredictionService, PredictionService>();
        services.AddScoped<IMLModelService, MLModelService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        services.AddOptions<DatasetImportOptions>()
            .Bind(configuration.GetSection(DatasetImportOptions.SectionName))
            .ValidateDataAnnotations();
        services.AddScoped<IDatasetImportService, DatasetImportService>();

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<AuditScope>();
        services.AddScoped<AuditLogInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            options
                .UseSqlServer(connectionString, sql =>
                    sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
                // Order matters: timestamps are set before the audit interceptor reads the values.
                .AddInterceptors(
                    serviceProvider.GetRequiredService<AuditableEntityInterceptor>(),
                    serviceProvider.GetRequiredService<AuditLogInterceptor>()));
    }

    private static void AddMachineLearning(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MLServiceOptions>()
            .Bind(configuration.GetSection(MLServiceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IMLPredictionClient, PythonMLClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<MLServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            if (!string.IsNullOrWhiteSpace(options.ApiKey))
            {
                client.DefaultRequestHeaders.Add(PythonMLClient.ApiKeyHeader, options.ApiKey);
            }
        });
    }

    private static void AddIdentityAndJwt(IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders(); // used for administrator password resets

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => Encoding.UTF8.GetByteCount(o.SigningKey) >= 32,
                "Jwt:SigningKey must be at least 32 bytes (256 bits).")
            .ValidateOnStart();

        services.AddSingleton<JwtTokenGenerator>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Configured lazily from validated JwtOptions, so configuration overrides (e.g. in tests) are honoured.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false; // keep "sub", "role", "name" exactly as issued
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = JwtTokenGenerator.CreateSigningKey(jwt.SigningKey),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = JwtTokenGenerator.NameClaim,
                    RoleClaimType = JwtTokenGenerator.RoleClaim,
                };

                // A deactivated account loses access immediately, even if its token has not expired.
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                        var userManager = context.HttpContext.RequestServices
                            .GetRequiredService<UserManager<ApplicationUser>>();
                        var user = userId is null ? null : await userManager.FindByIdAsync(userId);
                        if (user is null || !user.IsActive)
                        {
                            context.Fail("User account is inactive or no longer exists.");
                        }
                    },
                };
            });
    }
}
