using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Domain.Entities;

/// <summary>
/// Minimum-necessary patient record: pseudonymous code and sex only.
/// Age is stored on each specimen (age at collection).
/// </summary>
public class Patient : AuditableEntity
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public Sex Sex { get; set; } = Sex.Unknown;

    public ICollection<Specimen> Specimens { get; set; } = new List<Specimen>();
}
