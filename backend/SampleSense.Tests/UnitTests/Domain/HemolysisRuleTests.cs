using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Tests.UnitTests.Domain;

public class HemolysisRuleTests
{
    [Theory]
    [InlineData(250, 250, HemolysisBasedStatus.ThresholdExceeded)] // equal counts as exceeded (agreed >= rule)
    [InlineData(251, 250, HemolysisBasedStatus.ThresholdExceeded)]
    [InlineData(249.99, 250, HemolysisBasedStatus.BelowThreshold)]
    [InlineData(0, 60, HemolysisBasedStatus.BelowThreshold)]
    public void Evaluate_AppliesGreaterOrEqualRule(double hi, double threshold, HemolysisBasedStatus expected) =>
        Assert.Equal(expected, HemolysisRule.Evaluate((decimal)hi, (decimal)threshold));

    [Fact]
    public void Evaluate_MissingValues_AreUnknown()
    {
        Assert.Equal(HemolysisBasedStatus.Unknown, HemolysisRule.Evaluate(null, 250));
        Assert.Equal(HemolysisBasedStatus.Unknown, HemolysisRule.Evaluate(300, null));
    }

    [Fact]
    public void ForSpecimen_AnyExceededOrder_MakesSpecimenExceeded()
    {
        var status = HemolysisRule.ForSpecimen([HemolysisBasedStatus.BelowThreshold, HemolysisBasedStatus.Unknown, HemolysisBasedStatus.ThresholdExceeded]);
        Assert.Equal(HemolysisBasedStatus.ThresholdExceeded, status);
    }

    [Fact]
    public void ForSpecimen_AllBelow_IsBelow()
    {
        var status = HemolysisRule.ForSpecimen([HemolysisBasedStatus.BelowThreshold, HemolysisBasedStatus.BelowThreshold]);
        Assert.Equal(HemolysisBasedStatus.BelowThreshold, status);
    }

    [Fact]
    public void ForSpecimen_MissingOrUnknownResult_IsUnknown()
    {
        Assert.Equal(HemolysisBasedStatus.Unknown, HemolysisRule.ForSpecimen([HemolysisBasedStatus.BelowThreshold, null]));
        Assert.Equal(HemolysisBasedStatus.Unknown, HemolysisRule.ForSpecimen([HemolysisBasedStatus.BelowThreshold, HemolysisBasedStatus.Unknown]));
        Assert.Equal(HemolysisBasedStatus.Unknown, HemolysisRule.ForSpecimen(Array.Empty<HemolysisBasedStatus?>()));
    }
}
