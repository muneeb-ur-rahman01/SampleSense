using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

/// <summary>RULE-DERIVED status: HemolysisIndex compared with the orderable threshold. Not a laboratory rejection.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<HemolysisBasedStatus>))]
public enum HemolysisBasedStatus
{
    BelowThreshold,
    ThresholdExceeded,
    Unknown
}
