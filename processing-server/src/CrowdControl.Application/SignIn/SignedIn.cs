namespace CrowdControl.Application.SignIn;

public record SignedIn(string Token, DateTime ExpiresAt, bool MustChangePassword);