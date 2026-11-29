namespace SampleSense.Application.Common.Exceptions;

/// <summary>Requested resource does not exist (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message)
{
    public static NotFoundException For(string entity, object key) => new($"{entity} '{key}' was not found.");
}

/// <summary>Request conflicts with existing data, e.g. a duplicate unique value (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>Request is syntactically valid but fails validation rules (HTTP 400).</summary>
public class RequestValidationException(IDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;

    public RequestValidationException(string field, params string[] messages)
        : this(new Dictionary<string, string[]> { [field] = messages }) { }
}
