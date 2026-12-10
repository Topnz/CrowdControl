namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of a 400 from the Api (ASP.NET's ValidationProblemDetails, application/problem+json):
/// "errors" maps a field to its messages, e.g. { "name": ["The event already has a zone named ..."] }.
/// The dashboard runs in WebAssembly without ASP.NET's own ProblemDetails classes, so it has this
/// small copy with the fields it reads.
/// </summary>
public class ValidationProblemDto
{
    /// <summary>The problem's title.</summary>
    public string? Title { get; set; }
    /// <summary>The HTTP status, 400.</summary>
    public int? Status { get; set; }
    /// <summary>Each field's messages.</summary>
    public Dictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}
