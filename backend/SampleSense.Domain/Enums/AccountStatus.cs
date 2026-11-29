using System.Text.Json.Serialization;

namespace SampleSense.Domain.Enums;

/// <summary>
/// Approval state of a user account. Self-registered accounts start as PendingApproval and cannot sign in until an
/// administrator approves them and assigns a role.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<AccountStatus>))]
public enum AccountStatus
{
    Approved,
    PendingApproval,
    Rejected
}
