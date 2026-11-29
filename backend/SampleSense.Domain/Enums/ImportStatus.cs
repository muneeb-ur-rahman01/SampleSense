using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ImportStatus>))]
public enum ImportStatus
{
    Running,
    Completed,
    Failed
}
