namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of a 400 from the Api (ASP.NET's ValidationProblemDetails, application/problem+json):
/// "errors" maps a field to its messages, e.g. { "name": ["The event already has a zone named ..."] }.
/// The dashboard runs in WebAssembly without ASP.NET's own ProblemDetails classes, so it has this
/// small copy with the fields it reads.
/// </summary>
public class ValidationProblemDto
{
    public string? Title { get; set; }
    public int? Status { get; set; }
    public Dictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}
