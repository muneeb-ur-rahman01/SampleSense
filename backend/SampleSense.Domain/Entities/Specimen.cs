using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Domain.Entities;

/// <summary>One specimen collection event. A specimen can carry many laboratory orders.</summary>
public class Specimen : AuditableEntity
{
    public int Id { get; set; }
    public string SpecimenCode { get; set; } = string.Empty;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int? CollectorId { get; set; }
    public Collector? Collector { get; set; }

    public int SpecimenTypeId { get; set; }
    public SpecimenType SpecimenType { get; set; } = null!;

    public int? DrawSiteId { get; set; }
    public DrawSite? DrawSite { get; set; }

    public int NursingUnitId { get; set; }
    public NursingUnit NursingUnit { get; set; } = null!;

    public int EncounterTypeId { get; set; }
    public EncounterType EncounterType { get; set; } = null!;

    public int MedicalServiceId { get; set; }
    public MedicalService MedicalService { get; set; } = null!;

    // Age at collection. PatientAgeYears is null unless PatientAgeCategory == Exact.
    public byte? PatientAgeYears { get; set; }
    public AgeCategory PatientAgeCategory { get; set; } = AgeCategory.Unknown;

    // Imported records only know day-of-month and time, so CollectionDate stays null for them.
    public DateOnly? CollectionDate { get; set; }
    public byte CollectionDayOfMonth { get; set; }
    public TimeOnly CollectionTime { get; set; }

    // VERIFIED laboratory outcome only. Null until verified. Never written by the ML model.
    public ActualSampleStatus? ActualSampleStatus { get; set; }
    public string? ActualStatusReason { get; set; }
    public Guid? ActualStatusVerifiedByUserId { get; set; }
    public DateTime? ActualStatusVerifiedAt { get; set; }

    public bool HasSourceDataConflict { get; set; }

    public int? DatasetImportId { get; set; }
    public DatasetImport? DatasetImport { get; set; }

    public ICollection<SpecimenOrder> Orders { get; set; } = new List<SpecimenOrder>();
    public ICollection<Prediction> Predictions { get; set; } = new List<Prediction>();
}
