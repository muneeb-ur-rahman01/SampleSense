using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Infrastructure.Persistence.Configurations;

public class MLModelVersionConfiguration : IEntityTypeConfiguration<MLModelVersion>
{
    public void Configure(EntityTypeBuilder<MLModelVersion> b)
    {
        b.ToTable("MLModelVersions", t =>
            t.HasCheckConstraint(SqlCheck.Name("MLModelVersions", "MetricsJson"), "ISJSON([MetricsJson]) = 1"));

        b.Property(x => x.VersionLabel).HasMaxLength(50).IsRequired();
        b.Property(x => x.Algorithm).HasMaxLength(100).IsRequired();
        b.Property(x => x.TargetDefinition).HasMaxLength(500).IsRequired();
        b.Property(x => x.FeatureSetVersion).HasMaxLength(50).IsRequired();
        b.Property(x => x.MetricsJson).IsRequired();
        b.Property(x => x.ArtifactSha256).HasMaxLength(64).IsFixedLength().IsUnicode(false).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000);

        b.HasIndex(x => x.VersionLabel).IsUnique();

        // Only one active model version at a time.
        b.HasIndex(x => x.IsActive).IsUnique().HasFilter("[IsActive] = 1");
    }
}

public class PredictionConfiguration : IEntityTypeConfiguration<Prediction>
{
    public void Configure(EntityTypeBuilder<Prediction> b)
    {
        b.ToTable("Predictions", t =>
        {
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "PredictionStatus"),
                SqlCheck.InEnum<PredictionStatus>("PredictionStatus"));
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "PredictedRiskLevel"),
                "[PredictedRiskLevel] IS NULL OR " + SqlCheck.InEnum<RiskLevel>("PredictedRiskLevel"));
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "PredictedRedrawRisk"),
                SqlCheck.InEnum<PredictedRedrawRisk>("PredictedRedrawRisk"));
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "RiskProbability"),
                "[RiskProbability] IS NULL OR [RiskProbability] BETWEEN 0 AND 1");
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "InputFeaturesJson"),
                "ISJSON([InputFeaturesJson]) = 1");

            // A completed prediction must name its model version and risk level.
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "CompletedHasResult"),
                "[PredictionStatus] <> 'Completed' OR ([MLModelVersionId] IS NOT NULL AND [PredictedRiskLevel] IS NOT NULL)");

            // A non-completed prediction can never carry a result (no fabricated predictions).
            t.HasCheckConstraint(SqlCheck.Name("Predictions", "NotCompletedHasNoResult"),
                "[PredictionStatus] = 'Completed' OR ([PredictedRiskLevel] IS NULL AND [RiskProbability] IS NULL " +
                "AND [PredictedRedrawRisk] = 'Unknown')");
        });

        b.Property(x => x.RiskProbability).HasPrecision(5, 4);
        b.Property(x => x.PredictedRedrawRisk).HasDefaultValue(PredictedRedrawRisk.Unknown).HasSentinel(PredictedRedrawRisk.Unknown);
        b.Property(x => x.InputFeaturesJson).IsRequired();
        b.Property(x => x.ErrorMessage).HasMaxLength(500);

        b.HasOne(x => x.Specimen).WithMany(s => s.Predictions).HasForeignKey(x => x.SpecimenId);
        b.HasOne(x => x.MLModelVersion).WithMany().HasForeignKey(x => x.MLModelVersionId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RequestedByUserId);

        b.HasIndex(x => new { x.SpecimenId, x.RequestedAt }).IsDescending(false, true);
    }
}

public class PredictionFeedbackConfiguration : IEntityTypeConfiguration<PredictionFeedback>
{
    public void Configure(EntityTypeBuilder<PredictionFeedback> b)
    {
        b.Property(x => x.Comment).HasMaxLength(1000);

        b.HasOne(x => x.Prediction).WithMany(p => p.Feedback).HasForeignKey(x => x.PredictionId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SubmittedByUserId);
    }
}
