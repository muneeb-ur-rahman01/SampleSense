using SampleSense.Application.DTOs.DatasetImport;

namespace SampleSense.Application.Interfaces;

public interface IDatasetImportService
{
    /// <summary>
    /// Imports the cleaned Kaggle dataset (output of ml-service clean_data.py) in one all-or-nothing transaction.
    /// The run is recorded in DatasetImports whether it succeeds or fails.
    /// </summary>
    Task<DatasetImportDto> ImportKaggleDatasetAsync(Guid importedByUserId, CancellationToken ct);

    Task<IReadOnlyList<DatasetImportDto>> ListAsync(CancellationToken ct);
}
