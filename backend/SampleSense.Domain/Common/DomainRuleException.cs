namespace SampleSense.Domain.Common;

/// <summary>Thrown when an operation would break a business rule (returned to clients as 409 Conflict).</summary>
public class DomainRuleException(string message) : Exception(message);
