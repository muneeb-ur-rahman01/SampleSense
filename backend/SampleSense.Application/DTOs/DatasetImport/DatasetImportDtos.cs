using SampleSense.Domain.Enums;

namespace SampleSense.Application.DTOs.DatasetImport;

public sealed record DatasetImportDto(
    int Id,
    string SourceName,
    string FileName,
    string FileSha256,
    int RowsRead,
    int RowsImported,
    int ExactDuplicatesRemoved,
    int OrderDuplicatesResolved,
    int ConflictsFlagged,
    ImportStatus Status,
    Guid? ImportedByUserId,
    DateTime StartedAt,
    DateTime? CompletedAt,
    string? Notes);
