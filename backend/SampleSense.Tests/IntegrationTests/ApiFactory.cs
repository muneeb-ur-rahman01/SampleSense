using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SampleSense.Application.Interfaces;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Tests.IntegrationTests;

/// <summary>
/// Runs the real API in memory against a temporary SQL Server database
/// (created from the EF migrations and dropped after the tests). Requires local SQL Server.
/// Each test class using IClassFixture&lt;ApiFactory&gt; gets its own empty database.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "it-admin@samplesense.test";
    public const string AdminPassword = "It-Admin-Passw0rd!";

    private readonly string _connectionString =
        $"Server=localhost;Database=SampleSense_IT_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";

    public const string GatewaySecret = "integration-test-gateway-secret-0123456789";

    /// <summary>Set by subclasses that test the gateway-only access rule.</summary>
    protected virtual bool RequireGatewaySecret => false;

    /// <summary>Temporary folder used as DatasetImport:ProcessedFolder.</summary>
    public string ProcessedFolder { get; } = Path.Combine(Path.GetTempPath(), $"samplesense-it-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // no user-secrets, no Development settings
        builder.UseSetting("ConnectionStrings:SampleSenseDb", _connectionString);
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-at-least-32-bytes!");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("RateLimiting:LoginPermitsPerMinute", "1000");
        builder.UseSetting("RateLimiting:PermitsPerMinute", "100000");
        builder.UseSetting("RateLimiting:PredictionPermitsPerMinute", "1000");
        builder.UseSetting("RateLimiting:ImportPermitsPerHour", "1000");
        // Tests call the API directly; GatewaySecurityTests covers the gateway check with it switched on.
        builder.UseSetting("Gateway:RequireGatewaySecret", RequireGatewaySecret ? "true" : "false");
        builder.UseSetting("Gateway:SharedSecret", GatewaySecret);
        builder.UseSetting("DatasetImport:ProcessedFolder", ProcessedFolder);

        // Replace the HTTP client for the Python service with a controllable fake.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMLPredictionClient>();
            services.AddSingleton<FakeMLClient>();
            services.AddSingleton<IMLPredictionClient>(sp => sp.GetRequiredService<FakeMLClient>());
        });
    }

    public FakeMLClient ML => Services.GetRequiredService<FakeMLClient>();

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(ProcessedFolder);
        await using var context = CreateDbContext();
        await context.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await using var context = CreateDbContext();
        await context.Database.EnsureDeletedAsync();
        if (Directory.Exists(ProcessedFolder)) Directory.Delete(ProcessedFolder, recursive: true);
    }

    private AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);
}
