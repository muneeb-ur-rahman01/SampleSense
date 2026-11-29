using SampleSense.Domain.Common;
using SampleSense.Domain.Entities;

namespace SampleSense.Tests.UnitTests.Domain;

public class EffectivePeriodTests
{
    private static readonly DateOnly Jan1 = new(2026, 1, 1);
    private static readonly DateOnly Jun1 = new(2026, 6, 1);

    private static HemolysisThreshold Version(DateOnly? from, DateOnly? to = null, decimal value = 250) =>
        new() { ThresholdValue = value, EffectiveFrom = from, EffectiveTo = to };

    [Fact]
    public void NewVersion_ClosesBaseline()
    {
        var baseline = Version(from: null);

        var closed = EffectivePeriod.CloseCurrentForNewVersion([baseline], Jun1);

        Assert.Same(baseline, closed);
        Assert.Equal(Jun1, baseline.EffectiveTo);
    }

    [Fact]
    public void NewVersion_ClosesCurrentDatedVersion()
    {
        var current = Version(Jan1);

        EffectivePeriod.CloseCurrentForNewVersion([current], Jun1);

        Assert.Equal(Jun1, current.EffectiveTo);
    }

    [Fact]
    public void NewVersion_WithNoHistory_ClosesNothing()
    {
        Assert.Null(EffectivePeriod.CloseCurrentForNewVersion(Array.Empty<HemolysisThreshold>(), Jun1));
    }

    [Theory]
    [InlineData(2026, 1, 1)]  // same start date as existing version
    [InlineData(2025, 12, 1)] // before existing version (back-dating)
    public void NewVersion_OnOrBeforeExistingStart_IsRejected(int y, int m, int d)
    {
        var current = Version(Jan1);

        Assert.Throws<DomainRuleException>(() =>
            EffectivePeriod.CloseCurrentForNewVersion([current], new DateOnly(y, m, d)));
        Assert.Null(current.EffectiveTo); // history untouched
    }

    [Fact]
    public void NewVersion_OverlappingClosedVersion_IsRejected()
    {
        var closed = Version(Jan1, to: Jun1);

        Assert.Throws<DomainRuleException>(() =>
            EffectivePeriod.CloseCurrentForNewVersion([closed], new DateOnly(2026, 3, 1)));
    }

    [Fact]
    public void IsInEffect_EndDateIsExclusive()
    {
        var version = Version(Jan1, to: Jun1);

        Assert.True(EffectivePeriod.IsInEffect(version, Jan1));
        Assert.True(EffectivePeriod.IsInEffect(version, Jun1.AddDays(-1)));
        Assert.False(EffectivePeriod.IsInEffect(version, Jun1));
        Assert.False(EffectivePeriod.IsInEffect(version, Jan1.AddDays(-1)));
    }
}
