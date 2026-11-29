using SampleSense.Domain.Common;

namespace SampleSense.Domain.Entities;

/// <summary>A laboratory order (ORDERABLE) placed on a specimen.</summary>
public class SpecimenOrder : AuditableEntity
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = string.Empty;

    public int SpecimenId { get; set; }
    public Specimen Specimen { get; set; } = null!;

    public int OrderableId { get; set; }
    public Orderable Orderable { get; set; } = null!;

    public bool HasSourceDataConflict { get; set; }

    public HemolysisResult? HemolysisResult { get; set; }
}
