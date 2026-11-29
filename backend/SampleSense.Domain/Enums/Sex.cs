using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<Sex>))]
public enum Sex
{
    Male,
    Female,
    Unknown
}
