using System.ComponentModel.DataAnnotations;

namespace SampleSense.Infrastructure.DataImport;

/// <summary>Bound from the "DatasetImport" configuration section.</summary>
public sealed class DatasetImportOptions
{
    public const string SectionName = "DatasetImport";

    /// <summary>Folder with the output of clean_data.py. Relative paths are resolved from the API content root.</summary>
    [Required] public string ProcessedFolder { get; init; } = string.Empty;

    /// <summary>Specimens saved per database round-trip batch.</summary>
    [Range(100, 20000)] public int BatchSize { get; init; } = 2000;
}
