using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SampleSense.Domain.Entities;
using SampleSense.Domain.Enums;
using SampleSense.Infrastructure.Persistence;

namespace SampleSense.Tests.UnitTests.Persistence;

/// <summary>
/// Verifies the EF Core model enforces the agreed design rules.
/// Builds the SQL Server model only - no database connection is opened.
/// </summary>
public class AppDbContextModelTests
{
    private static IModel DesignTimeModel()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused")
            .Options;
        using var context = new AppDbContext(options);
        return context.GetService<IDesignTimeModel>().Model;
    }

    private static IEntityType Entity<T>(IModel model) => model.FindEntityType(typeof(T))!;

    [Fact]
    public void ApplicationForeignKeys_NeverCascadeDelete()
    {
        var model = DesignTimeModel();
        var cascading = model.GetEntityTypes()
            .Where(e => e.ClrType.Namespace == typeof(Specimen).Namespace)
            .SelectMany(e => e.GetForeignKeys())
            .Where(fk => fk.DeleteBehavior != DeleteBehavior.Restrict)
            .Select(fk => $"{fk.DeclaringEntityType.ClrType.Name} -> {fk.PrincipalEntityType.ClrType.Name}")
            .ToList();

        Assert.Empty(cascading);
    }

    [Theory]
    [InlineData(typeof(Specimen), nameof(Specimen.ActualSampleStatus))]
    [InlineData(typeof(HemolysisResult), nameof(HemolysisResult.HemolysisBasedStatus))]
    [InlineData(typeof(Prediction), nameof(Prediction.PredictionStatus))]
    [InlineData(typeof(Prediction), nameof(Prediction.PredictedRiskLevel))]
    [InlineData(typeof(Prediction), nameof(Prediction.PredictedRedrawRisk))]
    public void StatusEnums_AreStoredAsStrings(Type entity, string property)
    {
        var prop = DesignTimeModel().FindEntityType(entity)!.FindProperty(property)!;
        Assert.Equal(typeof(string), prop.GetTypeMapping().Converter?.ProviderClrType);
    }

    [Fact]
    public void ActualSampleStatus_IsNullable()
    {
        var prop = Entity<Specimen>(DesignTimeModel()).FindProperty(nameof(Specimen.ActualSampleStatus))!;
        Assert.True(prop.IsNullable);
    }

    [Fact]
    public void Predictions_HaveNoFabricationConstraints()
    {
        var names = Entity<Prediction>(DesignTimeModel()).GetCheckConstraints().Select(c => c.Name).ToList();

        Assert.Contains("CK_Predictions_CompletedHasResult", names);
        Assert.Contains("CK_Predictions_NotCompletedHasNoResult", names);
    }

    [Fact]
    public void HemolysisResult_StatusMustMatchRule()
    {
        var names = Entity<HemolysisResult>(DesignTimeModel()).GetCheckConstraints().Select(c => c.Name);
        Assert.Contains("CK_HemolysisResults_StatusMatchesRule", names);
    }

    [Fact]
    public void ThresholdUniqueIndex_AllowsOnlyOneBaselinePerOrderable()
    {
        var index = Entity<HemolysisThreshold>(DesignTimeModel()).GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name)
                .SequenceEqual([nameof(HemolysisThreshold.OrderableId), nameof(HemolysisThreshold.EffectiveFrom)]));

        Assert.True(index.IsUnique);
        Assert.Null(index.GetFilter()); // no "IS NOT NULL" filter => only one NULL EffectiveFrom allowed
    }

    [Fact]
    public void OnlyOneActiveModelVersion()
    {
        var index = Entity<MLModelVersion>(DesignTimeModel()).GetIndexes()
            .Single(i => i.Properties.Single().Name == nameof(MLModelVersion.IsActive));

        Assert.True(index.IsUnique);
        Assert.Equal("[IsActive] = 1", index.GetFilter());
    }
}
