using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

/// <summary>ML-predicted redraw risk. Unknown when the model does not support it or the prediction did not complete.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PredictedRedrawRisk>))]
public enum PredictedRedrawRisk
{
    True,
    False,
    Unknown
}
