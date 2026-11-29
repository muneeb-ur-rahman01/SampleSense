using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

/// <summary>How the patient age was reported. Source data censors ages as "&lt;18" and "&gt;89".</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AgeCategory>))]
public enum AgeCategory
{
    Exact,
    Under18,
    Over89,
    Unknown
}
