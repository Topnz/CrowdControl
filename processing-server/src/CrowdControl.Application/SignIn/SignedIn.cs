namespace CrowdControl.Application.SignIn;

/// <summary>
/// The result of a successful sign-in: the token, when it expires (UTC), and whether the password is
/// still the given one (ID-31).
/// </summary>
public record SignedIn(string Token, DateTime ExpiresAt, bool MustChangePassword);