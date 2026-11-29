using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> b)
    {
        b.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.AccountStatus).HasDefaultValue(AccountStatus.Approved).HasSentinel(AccountStatus.Approved);
        b.ToTable(t =>
        {
            t.HasCheckConstraint(SqlCheck.Name("AspNetUsers", "AccountStatus"), SqlCheck.InEnum<AccountStatus>("AccountStatus"));
            // A pending or rejected account can never be active.
            t.HasCheckConstraint(SqlCheck.Name("AspNetUsers", "ActiveRequiresApproval"),
                "[IsActive] = 0 OR [AccountStatus] = 'Approved'");
        });
    }
}
