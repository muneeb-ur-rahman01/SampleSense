namespace SampleSense.Domain.Common;

/// <summary>
/// Implemented by every entity that carries CreatedAt / UpdatedAt (UTC).
/// The values are set automatically by the persistence layer.
/// </summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime? UpdatedAt { get; set; }
}
