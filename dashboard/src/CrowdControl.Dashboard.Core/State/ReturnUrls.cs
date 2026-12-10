namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// The page Sign In returns to (ID-19). Only a path inside the dashboard is followed, never another
/// site, so a link such as <c>/sign-in?returnUrl=https://evil.example</c> cannot send the
/// organizer away after signing in.
/// </summary>
public static class ReturnUrls
{
    /// <summary>
    /// Sign In's address for a page given relative to the app's base (e.g. "events/123?feed=real").
    /// Sign In itself and the empty path (Home) need no return address.
    /// </summary>
    public static string SignInFor(string relativePath)
    {
        string path = relativePath.TrimStart('/');
        if (path.Length == 0 || IsSignIn(path))
        {
            return "sign-in";
        }
        return $"sign-in?returnUrl={Uri.EscapeDataString("/" + path)}";
    }

    /// <summary>
    /// The address to open after signing in: <paramref name="returnUrl"/> if it is a local path,
    /// otherwise Home ("").
    /// </summary>
    public static string AfterSignIn(string? returnUrl) => AfterSignIn(returnUrl, mustChangePassword: false);

    /// <summary>
    /// As <see cref="AfterSignIn(string?)"/>, but Settings while the organizer still has the
    /// password they were given (ID-31), whatever page they asked for.
    /// </summary>
    public static string AfterSignIn(string? returnUrl, bool mustChangePassword)
    {
        if (mustChangePassword)
        {
            return SettingsPage;
        }

        if (string.IsNullOrWhiteSpace(returnUrl)
            || !returnUrl.StartsWith('/')
            || returnUrl.StartsWith("//")
            || returnUrl.StartsWith("/\\")
            || IsSignIn(returnUrl.TrimStart('/')))
        {
            return "";
        }
        return returnUrl.TrimStart('/');
    }

    /// <summary>Settings, where the password is changed (ID-30, ID-31).</summary>
    public const string SettingsPage = "settings";

    private static bool IsSignIn(string path) =>
        path.Equals("sign-in", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("sign-in?", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("sign-in/", StringComparison.OrdinalIgnoreCase);
}
