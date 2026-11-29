using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleSense.Domain.Entities;

namespace SampleSense.Infrastructure.Persistence.Configurations;

public class NursingUnitConfiguration : IEntityTypeConfiguration<NursingUnit>
{
    public void Configure(EntityTypeBuilder<NursingUnit> b)
    {
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public class EncounterTypeConfiguration : IEntityTypeConfiguration<EncounterType>
{
    public void Configure(EntityTypeBuilder<EncounterType> b)
    {
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class MedicalServiceConfiguration : IEntityTypeConfiguration<MedicalService>
{
    public void Configure(EntityTypeBuilder<MedicalService> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class SpecimenTypeConfiguration : IEntityTypeConfiguration<SpecimenType>
{
    public void Configure(EntityTypeBuilder<SpecimenType> b)
    {
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public class DrawSiteConfiguration : IEntityTypeConfiguration<DrawSite>
{
    public void Configure(EntityTypeBuilder<DrawSite> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class OrderableConfiguration : IEntityTypeConfiguration<Orderable>
{
    public void Configure(EntityTypeBuilder<Orderable> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class CollectorConfiguration : IEntityTypeConfiguration<Collector>
{
    public void Configure(EntityTypeBuilder<Collector> b)
    {
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(150);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.Code).IsUnique();
    }
}
