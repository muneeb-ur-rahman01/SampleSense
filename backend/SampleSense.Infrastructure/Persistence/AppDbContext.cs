using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Identity;
using SampleSense.Infrastructure.Persistence.ReadModels;

namespace SampleSense.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    // Master data
    public DbSet<NursingUnit> NursingUnits => Set<NursingUnit>();
    public DbSet<EncounterType> EncounterTypes => Set<EncounterType>();
    public DbSet<MedicalService> MedicalServices => Set<MedicalService>();
    public DbSet<SpecimenType> SpecimenTypes => Set<SpecimenType>();
    public DbSet<DrawSite> DrawSites => Set<DrawSite>();
    public DbSet<Orderable> Orderables => Set<Orderable>();
    public DbSet<Collector> Collectors => Set<Collector>();

    // Clinical / laboratory data
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Specimen> Specimens => Set<Specimen>();
    public DbSet<SpecimenOrder> SpecimenOrders => Set<SpecimenOrder>();
    public DbSet<HemolysisResult> HemolysisResults => Set<HemolysisResult>();

    // Rules and costs (effective-dated)
    public DbSet<HemolysisThreshold> HemolysisThresholds => Set<HemolysisThreshold>();
    public DbSet<RedrawCost> RedrawCosts => Set<RedrawCost>();

    // Machine learning
    public DbSet<MLModelVersion> MLModelVersions => Set<MLModelVersion>();
    public DbSet<Prediction> Predictions => Set<Prediction>();
    public DbSet<PredictionFeedback> PredictionFeedback => Set<PredictionFeedback>();

    // Governance
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<DatasetImport> DatasetImports => Set<DatasetImport>();

    // Read models (database views)
    public DbSet<SpecimenHemolysisStatusView> SpecimenHemolysisStatuses => Set<SpecimenHemolysisStatusView>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tables

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            // CreatedAt gets a database default as a safety net for inserts made outside EF.
            if (typeof(IAuditable).IsAssignableFrom(entityType.ClrType))
            {
                entityType.FindProperty(nameof(IAuditable.CreatedAt))!
                    .SetDefaultValueSql("SYSUTCDATETIME()");
            }

            // Clinical data is never removed by cascading deletes (SQL: ON DELETE NO ACTION).
            if (entityType.ClrType.Namespace == typeof(Specimen).Namespace)
            {
                foreach (var foreignKey in entityType.GetForeignKeys())
                {
                    foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
                }
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // datetime2(3), always UTC by convention.
        configurationBuilder.Properties<DateTime>().HavePrecision(3);

        // Enums stored as readable strings (validated with CHECK constraints in the configurations).
        configurationBuilder.Properties<ActualSampleStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<HemolysisBasedStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<RiskLevel>().HaveConversion<string>().HaveMaxLength(10);
        configurationBuilder.Properties<PredictedRedrawRisk>().HaveConversion<string>().HaveMaxLength(10);
        configurationBuilder.Properties<PredictionStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<Sex>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<AgeCategory>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ResultSource>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ImportStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<AccountStatus>().HaveConversion<string>().HaveMaxLength(20);
    }
}
