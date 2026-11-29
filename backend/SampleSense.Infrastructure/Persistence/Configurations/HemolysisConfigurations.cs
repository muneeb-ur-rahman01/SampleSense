using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Infrastructure.Persistence.Configurations;

public class HemolysisResultConfiguration : IEntityTypeConfiguration<HemolysisResult>
{
    public void Configure(EntityTypeBuilder<HemolysisResult> b)
    {
        b.ToTable("HemolysisResults", t =>
        {
            t.HasCheckConstraint(SqlCheck.Name("HemolysisResults", "HemolysisIndex"),
                "[HemolysisIndex] IS NULL OR [HemolysisIndex] >= 0");
            t.HasCheckConstraint(SqlCheck.Name("HemolysisResults", "HemolysisBasedStatus"),
                SqlCheck.InEnum<HemolysisBasedStatus>("HemolysisBasedStatus"));
            t.HasCheckConstraint(SqlCheck.Name("HemolysisResults", "ResultSource"),
                SqlCheck.InEnum<ResultSource>("ResultSource"));

            // The rule-derived status must always agree with the agreed rule (HI >= threshold).
            // Missing HI or missing threshold => Unknown.
            t.HasCheckConstraint(SqlCheck.Name("HemolysisResults", "StatusMatchesRule"),
                "(([HemolysisIndex] IS NULL OR [AppliedThresholdValue] IS NULL) AND [HemolysisBasedStatus] = 'Unknown') " +
                "OR ([HemolysisIndex] IS NOT NULL AND [AppliedThresholdValue] IS NOT NULL AND [HemolysisBasedStatus] = " +
                "CASE WHEN [HemolysisIndex] >= [AppliedThresholdValue] THEN 'ThresholdExceeded' ELSE 'BelowThreshold' END)");
        });

        b.Property(x => x.HemolysisIndex).HasPrecision(8, 2);
        b.Property(x => x.AppliedThresholdValue).HasPrecision(8, 2);
        b.Property(x => x.StatusRule).HasMaxLength(50).IsRequired();

        // One result per order.
        b.HasOne(x => x.SpecimenOrder).WithOne(o => o.HemolysisResult)
            .HasForeignKey<HemolysisResult>(x => x.SpecimenOrderId);
        b.HasOne(x => x.HemolysisThreshold).WithMany().HasForeignKey(x => x.HemolysisThresholdId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.EnteredByUserId);

        b.HasIndex(x => x.HemolysisBasedStatus);
    }
}

public class HemolysisThresholdConfiguration : IEntityTypeConfiguration<HemolysisThreshold>
{
    public void Configure(EntityTypeBuilder<HemolysisThreshold> b)
    {
        b.ToTable("HemolysisThresholds", t =>
        {
            t.HasCheckConstraint(SqlCheck.Name("HemolysisThresholds", "ThresholdValue"), "[ThresholdValue] > 0");
            t.HasCheckConstraint(SqlCheck.Name("HemolysisThresholds", "EffectiveRange"),
                "[EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] > [EffectiveFrom]");
        });

        b.Property(x => x.ThresholdValue).HasPrecision(8, 2);
        b.Property(x => x.Notes).HasMaxLength(250);

        b.HasOne(x => x.Orderable).WithMany(o => o.Thresholds).HasForeignKey(x => x.OrderableId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId);

        // HasFilter(null) removes EF's default "WHERE EffectiveFrom IS NOT NULL" filter,
        // so each orderable can have only ONE baseline (EffectiveFrom = NULL) row.
        b.HasIndex(x => new { x.OrderableId, x.EffectiveFrom })
            .IsUnique()
            .HasFilter(null)
            .IncludeProperties(x => new { x.EffectiveTo, x.ThresholdValue });
    }
}

public class RedrawCostConfiguration : IEntityTypeConfiguration<RedrawCost>
{
    public void Configure(EntityTypeBuilder<RedrawCost> b)
    {
        b.ToTable("RedrawCosts", t =>
        {
            t.HasCheckConstraint(SqlCheck.Name("RedrawCosts", "Cost"), "[Cost] >= 0");
            t.HasCheckConstraint(SqlCheck.Name("RedrawCosts", "EffectiveRange"),
                "[EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] > [EffectiveFrom]");
        });

        b.Property(x => x.Cost).HasPrecision(10, 2);

        b.HasOne(x => x.EncounterType).WithMany().HasForeignKey(x => x.EncounterTypeId);

        b.HasIndex(x => new { x.EncounterTypeId, x.EffectiveFrom })
            .IsUnique()
            .HasFilter(null)
            .IncludeProperties(x => new { x.EffectiveTo, x.Cost });
    }
}
