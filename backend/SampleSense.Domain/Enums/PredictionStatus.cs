using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<PredictionStatus>))]
public enum PredictionStatus
{
    Completed,
    Pending,
    Failed,
    ServiceUnavailable
}
