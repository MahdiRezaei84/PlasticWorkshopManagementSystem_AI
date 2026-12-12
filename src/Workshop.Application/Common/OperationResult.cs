namespace Workshop.Application.Common;

/// <summary>
/// Result of a mutating operation. The message is defined in a feature's Messages class and is only displayed by the UI.
/// </summary>
public sealed class OperationResult
{
    private static readonly Dictionary<string, string> NoFieldErrors = new();

    private OperationResult(bool isSucceeded, string message, IReadOnlyDictionary<string, string> fieldErrors)
    {
        IsSucceeded = isSucceeded;
        Message = message;
        FieldErrors = fieldErrors;
    }

    public bool IsSucceeded { get; }

    public string Message { get; }

    /// <summary>Validation errors keyed by the form field (property) name.</summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; }

    public static OperationResult Success(string message) => new(true, message, NoFieldErrors);

    public static OperationResult Failed(string message) => new(false, message, NoFieldErrors);

    public static OperationResult Failed(string message, IReadOnlyDictionary<string, string> fieldErrors)
    {
        ArgumentNullException.ThrowIfNull(fieldErrors);
        return new(false, message, new Dictionary<string, string>(fieldErrors));
    }
}
