using System.ComponentModel.DataAnnotations;

namespace SampleSense.Application.DTOs.MasterData;

/// <summary>Describes one lookup table, e.g. Key = "encounter-types".</summary>
public sealed record LookupTypeDto(string Key, string DisplayName, int MaxLength);

public sealed record LookupItemDto(int Id, string Name, bool IsActive);

/// <summary>Create or rename a lookup item. The per-table maximum length is checked by the service.</summary>
public sealed record SaveLookupItemRequest([Required, StringLength(100, MinimumLength = 1)] string Name);
