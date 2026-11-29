using SampleSense.Application.DTOs.MasterData;

namespace SampleSense.Application.Interfaces;

/// <summary>Generic management of simple master-data tables, addressed by a type key such as "encounter-types".</summary>
public interface ILookupService
{
    IReadOnlyList<LookupTypeDto> GetTypes();
    Task<IReadOnlyList<LookupItemDto>> ListAsync(string type, bool includeInactive, CancellationToken cancellationToken);
    Task<LookupItemDto> GetAsync(string type, int id, CancellationToken cancellationToken);
    Task<LookupItemDto> CreateAsync(string type, string name, CancellationToken cancellationToken);
    Task<LookupItemDto> RenameAsync(string type, int id, string name, CancellationToken cancellationToken);
    Task<LookupItemDto> SetActiveAsync(string type, int id, bool isActive, CancellationToken cancellationToken);
}
