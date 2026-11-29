using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Infrastructure.Persistence.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> b)
    {
        b.ToTable("Patients", t =>
            t.HasCheckConstraint(SqlCheck.Name("Patients", "Sex"), SqlCheck.InEnum<Sex>("Sex")));

        b.Property(x => x.PatientCode).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.PatientCode).IsUnique();
    }
}

public class SpecimenConfiguration : IEntityTypeConfiguration<Specimen>
{
    public void Configure(EntityTypeBuilder<Specimen> b)
    {
        b.ToTable("Specimens", t =>
        {
            t.HasCheckConstraint(SqlCheck.Name("Specimens", "PatientAgeCategory"),
                SqlCheck.InEnum<AgeCategory>("PatientAgeCategory"));

            // Exact age is present if and only if the category is 'Exact'.
            t.HasCheckConstraint(SqlCheck.Name("Specimens", "AgeConsistency"),
                "([PatientAgeCategory] = 'Exact' AND [PatientAgeYears] IS NOT NULL AND [PatientAgeYears] <= 120) " +
                "OR ([PatientAgeCategory] <> 'Exact' AND [PatientAgeYears] IS NULL)");

            t.HasCheckConstraint(SqlCheck.Name("Specimens", "CollectionDayOfMonth"),
                "[CollectionDayOfMonth] BETWEEN 1 AND 31");

            t.HasCheckConstraint(SqlCheck.Name("Specimens", "CollectionDateMatchesDay"),
                "[CollectionDate] IS NULL OR [CollectionDayOfMonth] = DAY([CollectionDate])");

            t.HasCheckConstraint(SqlCheck.Name("Specimens", "ActualSampleStatus"),
                "[ActualSampleStatus] IS NULL OR " + SqlCheck.InEnum<ActualSampleStatus>("ActualSampleStatus"));

            // An Accepted/Rejected outcome must record who verified it and when.
            t.HasCheckConstraint(SqlCheck.Name("Specimens", "ActualStatusVerified"),
                "[ActualSampleStatus] IS NULL OR [ActualSampleStatus] NOT IN ('Accepted', 'Rejected') " +
                "OR ([ActualStatusVerifiedByUserId] IS NOT NULL AND [ActualStatusVerifiedAt] IS NOT NULL)");
        });

        b.Property(x => x.SpecimenCode).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.SpecimenCode).IsUnique();

        b.Property(x => x.CollectionTime).HasPrecision(0);
        b.Property(x => x.ActualStatusReason).HasMaxLength(250);
        b.Property(x => x.HasSourceDataConflict).HasDefaultValue(false);

        b.HasOne(x => x.Patient).WithMany(p => p.Specimens).HasForeignKey(x => x.PatientId);
        b.HasOne(x => x.Collector).WithMany().HasForeignKey(x => x.CollectorId);
        b.HasOne(x => x.SpecimenType).WithMany().HasForeignKey(x => x.SpecimenTypeId);
        b.HasOne(x => x.DrawSite).WithMany().HasForeignKey(x => x.DrawSiteId);
        b.HasOne(x => x.NursingUnit).WithMany().HasForeignKey(x => x.NursingUnitId);
        b.HasOne(x => x.EncounterType).WithMany().HasForeignKey(x => x.EncounterTypeId);
        b.HasOne(x => x.MedicalService).WithMany().HasForeignKey(x => x.MedicalServiceId);
        b.HasOne(x => x.DatasetImport).WithMany().HasForeignKey(x => x.DatasetImportId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActualStatusVerifiedByUserId);

        // Reporting indexes (FK indexes on PatientId / CollectorId are created by convention).
        b.HasIndex(x => new { x.EncounterTypeId, x.CollectionDayOfMonth });
        b.HasIndex(x => x.ActualSampleStatus).HasFilter("[ActualSampleStatus] IS NOT NULL");
    }
}

public class SpecimenOrderConfiguration : IEntityTypeConfiguration<SpecimenOrder>
{
    public void Configure(EntityTypeBuilder<SpecimenOrder> b)
    {
        b.Property(x => x.OrderCode).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.OrderCode).IsUnique();
        b.Property(x => x.HasSourceDataConflict).HasDefaultValue(false);

        b.HasOne(x => x.Specimen).WithMany(s => s.Orders).HasForeignKey(x => x.SpecimenId);
        b.HasOne(x => x.Orderable).WithMany().HasForeignKey(x => x.OrderableId);

        b.HasIndex(x => x.SpecimenId).IncludeProperties(x => x.OrderableId);
    }
}
