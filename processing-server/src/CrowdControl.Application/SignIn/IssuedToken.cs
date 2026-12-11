namespace CrowdControl.Application.SignIn;

/// <summary>A signed token and when it expires (UTC).</summary>
public record IssuedToken(string Token, DateTime ExpiresAt);