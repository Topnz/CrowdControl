namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// Thrown by an adapter when the Api answers 400. <see cref="Errors"/> maps a field to its
/// messages, so a page can show each message next to its field. The keys are the fields' JSON
/// names with a lower-case first letter in every part ("name", "area", "area[1].latitude"): the
/// Api mixes "Name" (from the DTO's attributes) and "name" (from the domain), so the adapter
/// normalizes them, and a page only has to look up one spelling.
/// </summary>
public class ApiValidationException : Exception
{
    /// <summary>Each field's messages, keyed by the field's camelCase JSON path.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    /// <summary>Creates the exception with the Api's messages per field.</summary>
    public ApiValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("The Api rejected the request: " + string.Join("; ", errors.Select(error => $"{error.Key}: {string.Join(" ", error.Value)}")))
    {
        Errors = errors;
    }

    /// <summary>The messages for one field, or none.</summary>
    public IReadOnlyList<string> For(string field)
    {
        return Errors.TryGetValue(field, out string[]? messages) ? messages : [];
    }
}
