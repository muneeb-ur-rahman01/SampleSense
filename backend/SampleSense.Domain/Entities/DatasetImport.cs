using SampleSense.Domain.Common;
using SampleSense.Domain.Enums;

namespace SampleSense.Domain.Entities;

/// <summary>Lineage record for each dataset import run.</summary>
public class DatasetImport : AuditableEntity
{
    public int Id { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FileSha256 { get; set; } = string.Empty;

    public int RowsRead { get; set; }
    public int RowsImported { get; set; }
    public int ExactDuplicatesRemoved { get; set; }
    public int OrderDuplicatesResolved { get; set; }
    public int ConflictsFlagged { get; set; }

    public ImportStatus Status { get; set; } = ImportStatus.Running;
    public Guid? ImportedByUserId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Notes { get; set; }
}
