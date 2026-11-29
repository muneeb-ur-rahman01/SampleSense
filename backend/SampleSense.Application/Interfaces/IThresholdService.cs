using SampleSense.Application.DTOs.Thresholds;

namespace SampleSense.Application.Interfaces;

public interface IThresholdService
{
    Task<IReadOnlyList<ThresholdDto>> ListAsync(int? orderableId, CancellationToken cancellationToken);

    /// <summary>The threshold version in effect for an orderable on a date, or null if none applies.</summary>
    Task<ThresholdDto?> GetInEffectAsync(int orderableId, DateOnly date, CancellationToken cancellationToken);

    Task<ThresholdDto> CreateVersionAsync(CreateThresholdRequest request, Guid userId, CancellationToken cancellationToken);
}

public interface IRedrawCostService
{
    Task<IReadOnlyList<RedrawCostDto>> ListAsync(int? encounterTypeId, CancellationToken cancellationToken);
    Task<RedrawCostDto?> GetInEffectAsync(int encounterTypeId, DateOnly date, CancellationToken cancellationToken);
    Task<RedrawCostDto> CreateVersionAsync(CreateRedrawCostRequest request, CancellationToken cancellationToken);
}
