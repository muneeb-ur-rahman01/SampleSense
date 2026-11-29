using System.Text.Json.Serialization;
using CsvHelper.Configuration.Attributes;

namespace SampleSense.Infrastructure.DataImport;

// Row shapes of the processed files written by ml-service/src/preprocessing/clean_data.py.

internal sealed class PatientRow
{
    [Name("PATIENT_ID")] public string PatientId { get; set; } = string.Empty;
    [Name("PATIENT_SEX")] public string Sex { get; set; } = string.Empty;
}

internal sealed class SpecimenRow
{
    [Name("SPECIMEN_ID")] public string SpecimenId { get; set; } = string.Empty;
    [Name("PATIENT_ID")] public string PatientId { get; set; } = string.Empty;
    [Name("COLLECTOR_ID")] public string? CollectorId { get; set; }
    [Name("SPECIMEN_TYPE")] public string SpecimenType { get; set; } = string.Empty;
    [Name("DRAW_SITE")] public string? DrawSite { get; set; }
    [Name("NURSING_UNIT")] public string NursingUnit { get; set; } = string.Empty;
    [Name("ENCOUNTER_TYPE")] public string EncounterType { get; set; } = string.Empty;
    [Name("MEDICAL_SERVICE")] public string MedicalService { get; set; } = string.Empty;
    [Name("COLLECTION_DAY")] public int CollectionDay { get; set; }
    [Name("COLLECTION_TIME")] public string CollectionTime { get; set; } = string.Empty;
    [Name("PATIENT_AGE_YEARS")] public int? PatientAgeYears { get; set; }
    [Name("PATIENT_AGE_CATEGORY")] public string PatientAgeCategory { get; set; } = string.Empty;
    [Name("HAS_SOURCE_CONFLICT")] public bool HasSourceConflict { get; set; }
}

internal sealed class OrderRow
{
    [Name("ORDER_ID")] public string OrderId { get; set; } = string.Empty;
    [Name("SPECIMEN_ID")] public string SpecimenId { get; set; } = string.Empty;
    [Name("ORDERABLE")] public string Orderable { get; set; } = string.Empty;
    [Name("HEMOLYSIS_INDEX")] public decimal? HemolysisIndex { get; set; }
    [Name("HAS_SOURCE_CONFLICT")] public bool HasSourceConflict { get; set; }
}

internal sealed class ThresholdRow
{
    [Name("ORDERABLE")] public string Orderable { get; set; } = string.Empty;
    [Name("HI_REDRAW_THRESHOLD")] public decimal Threshold { get; set; }
}

internal sealed class CostRow
{
    [Name("ENCOUNTER_TYPE")] public string EncounterType { get; set; } = string.Empty;
    [Name("REDRAW_COST")] public decimal Cost { get; set; }
}

/// <summary>cleaning_report.json (only the fields the importer needs).</summary>
internal sealed class CleaningReport
{
    [JsonPropertyName("rawFiles")] public Dictionary<string, string> RawFiles { get; set; } = [];
    [JsonPropertyName("processedFiles")] public Dictionary<string, string> ProcessedFiles { get; set; } = [];
    [JsonPropertyName("counts")] public CleaningCounts Counts { get; set; } = new();
}

internal sealed class CleaningCounts
{
    [JsonPropertyName("rowsRead")] public int RowsRead { get; set; }
    [JsonPropertyName("exactDuplicatesRemoved")] public int ExactDuplicatesRemoved { get; set; }
    [JsonPropertyName("orderDuplicateRowsRemoved")] public int OrderDuplicateRowsRemoved { get; set; }
}
