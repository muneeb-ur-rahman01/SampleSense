using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

/// <summary>Verified laboratory outcome. Only set by an authorised user - never by the ML model.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ActualSampleStatus>))]
public enum ActualSampleStatus
{
    Accepted,
    Rejected,
    Pending,
    NotApplicable
}
