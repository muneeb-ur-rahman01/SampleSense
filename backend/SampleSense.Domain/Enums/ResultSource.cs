using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ResultSource>))]
public enum ResultSource
{
    Imported,
    Manual,
    Instrument
}
