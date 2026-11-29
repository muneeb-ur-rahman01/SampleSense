using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SampleSense.Infrastructure.Persistence.ReadModels;

/// <summary>
/// Read-only view (vw_SpecimenHemolysisStatus) giving the specimen-level RULE-DERIVED status flags, so reports
/// can aggregate them in SQL. Same rule as HemolysisRule.ForSpecimen:
/// AnyExceeded => ThresholdExceeded; else AllBelow => BelowThreshold; else Unknown.
/// </summary>
public sealed class SpecimenHemolysisStatusView
{
    public const string ViewName = "vw_SpecimenHemolysisStatus";

    public int SpecimenId { get; init; }
    public bool AnyExceeded { get; init; }
    public bool AllBelow { get; init; }

    public const string CreateSql = """
        CREATE VIEW dbo.vw_SpecimenHemolysisStatus AS
        SELECT s.Id AS SpecimenId,
               CAST(CASE WHEN EXISTS (
                        SELECT 1 FROM dbo.SpecimenOrders o
                        JOIN dbo.HemolysisResults r ON r.SpecimenOrderId = o.Id
                        WHERE o.SpecimenId = s.Id AND r.HemolysisBasedStatus = 'ThresholdExceeded')
                    THEN 1 ELSE 0 END AS bit) AS AnyExceeded,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.SpecimenOrders o WHERE o.SpecimenId = s.Id)
                         AND NOT EXISTS (
                            SELECT 1 FROM dbo.SpecimenOrders o
                            LEFT JOIN dbo.HemolysisResults r ON r.SpecimenOrderId = o.Id
                            WHERE o.SpecimenId = s.Id AND (r.Id IS NULL OR r.HemolysisBasedStatus <> 'BelowThreshold'))
                    THEN 1 ELSE 0 END AS bit) AS AllBelow
        FROM dbo.Specimens s;
        """;
}

public class SpecimenHemolysisStatusViewConfiguration : IEntityTypeConfiguration<SpecimenHemolysisStatusView>
{
    public void Configure(EntityTypeBuilder<SpecimenHemolysisStatusView> b)
    {
        b.HasNoKey();
        b.ToView(SpecimenHemolysisStatusView.ViewName);
    }
}
