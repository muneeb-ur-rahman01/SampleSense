using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.Property(x => x.Action).HasMaxLength(50).IsRequired();
        b.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(64);
        b.Property(x => x.CorrelationId).HasMaxLength(64);
        b.Property(x => x.OccurredAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);

        b.HasIndex(x => x.OccurredAt);
        b.HasIndex(x => new { x.EntityName, x.EntityId });
    }
}

public class DatasetImportConfiguration : IEntityTypeConfiguration<DatasetImport>
{
    public void Configure(EntityTypeBuilder<DatasetImport> b)
    {
        b.ToTable("DatasetImports", t =>
            t.HasCheckConstraint(SqlCheck.Name("DatasetImports", "Status"), SqlCheck.InEnum<ImportStatus>("Status")));

        b.Property(x => x.SourceName).HasMaxLength(100).IsRequired();
        b.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        b.Property(x => x.FileSha256).HasMaxLength(64).IsFixedLength().IsUnicode(false).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000);

        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ImportedByUserId);
    }
}
