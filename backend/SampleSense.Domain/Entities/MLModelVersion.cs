using SampleSense.Domain.Common;

namespace SampleSense.Domain.Entities;

public class MLModelVersion : AuditableEntity
{
    public int Id { get; set; }
    public string VersionLabel { get; set; } = string.Empty;
    public string Algorithm { get; set; } = string.Empty;
    public string TargetDefinition { get; set; } = string.Empty;
    public string FeatureSetVersion { get; set; } = string.Empty;

    /// <summary>A risk probability may only be displayed when the model is calibrated.</summary>
    public bool IsCalibrated { get; set; }

    public string MetricsJson { get; set; } = "{}";
    public string ArtifactSha256 { get; set; } = string.Empty;
    public DateTime TrainedAt { get; set; }

    /// <summary>At most one model version can be active (enforced by a filtered unique index).</summary>
    public bool IsActive { get; set; }
    public string? Notes { get; set; }
}
