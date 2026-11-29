using SampleSense.Domain.Common;

namespace SampleSense.Domain.Entities;

/// <summary>Redraw cost per encounter type. The source states no currency, so none is stored.</summary>
public class RedrawCost : AuditableEntity, IEffectiveDated
{
    public int Id { get; set; }

    public int EncounterTypeId { get; set; }
    public EncounterType EncounterType { get; set; } = null!;

    public decimal Cost { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
}
