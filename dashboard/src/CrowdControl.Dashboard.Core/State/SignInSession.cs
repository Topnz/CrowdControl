using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// The signed-in organizer as the dashboard keeps it in the browser's sessionStorage (ID-19,
/// CLAUDE.md §9.1): the token from <c>POST /auth/login</c>, when it expires, and the username
/// typed on Sign In (the fake token in <c>?feed=fake</c> is not a JWT, so the name is not read
/// from the token).
/// </summary>
public sealed record SignInSession(string Username, string Token, DateTime ExpiresAtUtc, bool MustChangePassword)
{
    /// <summary>The session from a successful sign-in.</summary>
    public static SignInSession From(string username, LoginResponseDto response) =>
        new(username.Trim(), response.Token, AsUtc(response.ExpiresAt), response.MustChangePassword);

    /// <summary>True while there is a token that has not expired at <paramref name="nowUtc"/>.</summary>
    public bool IsValidAt(DateTime nowUtc) =>
        !string.IsNullOrWhiteSpace(Token) && AsUtc(nowUtc) < AsUtc(ExpiresAtUtc);

    // The Api sends the expiry with "Z"; a time without a kind is read as UTC, never as local time
    private static DateTime AsUtc(DateTime time) => time.Kind switch
    {
        DateTimeKind.Utc => time,
        DateTimeKind.Local => time.ToUniversalTime(),
        _ => DateTime.SpecifyKind(time, DateTimeKind.Utc)
    };
}
