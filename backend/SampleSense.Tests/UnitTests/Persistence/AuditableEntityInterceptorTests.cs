using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SampleSense.Domain.Entities;
using SampleSense.Infrastructure.Persistence;
using SampleSense.Infrastructure.Persistence.Interceptors;

namespace SampleSense.Tests.UnitTests.Persistence;

public class AuditableEntityInterceptorTests
{
    private static (AppDbContext Context, FakeTimeProvider Clock) CreateContext()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 8, 30, 0, TimeSpan.Zero));
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new AuditableEntityInterceptor(clock))
            .Options;
        return (new AppDbContext(options), clock);
    }

    [Fact]
    public async Task Insert_SetsCreatedAt_AndLeavesUpdatedAtNull()
    {
        var (context, clock) = CreateContext();
        var unit = new NursingUnit { Code = "UNIT_10" };

        context.NursingUnits.Add(unit);
        await context.SaveChangesAsync();

        Assert.Equal(clock.GetUtcNow().UtcDateTime, unit.CreatedAt);
        Assert.Null(unit.UpdatedAt);
    }

    [Fact]
    public async Task Update_SetsUpdatedAt_AndNeverChangesCreatedAt()
    {
        var (context, clock) = CreateContext();
        var unit = new NursingUnit { Code = "UNIT_10" };
        context.NursingUnits.Add(unit);
        await context.SaveChangesAsync();
        var createdAt = unit.CreatedAt;

        clock.Advance(TimeSpan.FromHours(2));
        unit.IsActive = false;
        unit.CreatedAt = DateTime.UtcNow.AddYears(-5); // attempted tampering
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();
        var reloaded = await context.NursingUnits.SingleAsync();
        Assert.Equal(createdAt, reloaded.CreatedAt);
        Assert.Equal(clock.GetUtcNow().UtcDateTime, reloaded.UpdatedAt);
    }
}
