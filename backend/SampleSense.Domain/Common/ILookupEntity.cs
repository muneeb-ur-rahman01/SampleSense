namespace SampleSense.Domain.Common;

/// <summary>
/// A simple master-data (lookup) entity with one unique text value.
/// LookupValue is implemented explicitly, so it maps onto each entity's real column (Code or Name)
/// without creating an extra database column.
/// </summary>
public interface ILookupEntity
{
    int Id { get; }
    string LookupValue { get; set; }
    bool IsActive { get; set; }
}
