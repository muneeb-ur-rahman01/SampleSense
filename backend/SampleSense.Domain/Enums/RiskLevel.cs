using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

/// <summary>ML-predicted risk level.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RiskLevel>))]
public enum RiskLevel
{
    Low,
    Medium,
    High
}
