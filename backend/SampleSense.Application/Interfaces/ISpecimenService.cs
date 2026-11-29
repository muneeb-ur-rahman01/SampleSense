using SampleSense.Application.DTOs.Common;
using SampleSense.Application.DTOs.Patient;
using SampleSense.Application.DTOs.Specimen;

namespace SampleSense.Application.Interfaces;

public interface ISpecimenService
{
    Task<PagedResult<SpecimenSummaryDto>> SearchAsync(SpecimenQuery query, CancellationToken ct);
    Task<SpecimenDetailDto> GetAsync(int id, CancellationToken ct);
    Task<SpecimenDetailDto> CreateAsync(CreateSpecimenRequest request, CancellationToken ct);

    /// <summary>Records a VERIFIED laboratory outcome for the specimen.</summary>
    Task<SpecimenDetailDto> SetActualOutcomeAsync(int id, SetActualOutcomeRequest request, Guid verifiedByUserId, CancellationToken ct);
}

public interface IHemolysisService
{
    /// <summary>Records the HI for an order and derives its status with the threshold in effect. Never overwrites.</summary>
    Task<HemolysisResultDto> RecordResultAsync(int specimenOrderId, decimal hemolysisIndex, Guid enteredByUserId, CancellationToken ct);

    Task<PagedResult<HemolysisResultRowDto>> SearchAsync(HemolysisResultQuery query, CancellationToken ct);
}

public interface IPatientService
{
    Task<PagedResult<PatientDto>> SearchAsync(PatientQuery query, CancellationToken ct);
    Task<PatientDto> GetAsync(int id, CancellationToken ct);
    Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct);
}

public interface ICollectorService
{
    Task<PagedResult<CollectorDto>> SearchAsync(CollectorQuery query, CancellationToken ct);
    Task<CollectorDto> UpdateAsync(int id, UpdateCollectorRequest request, CancellationToken ct);
    Task<CollectorDto> SetActiveAsync(int id, bool isActive, CancellationToken ct);
}
