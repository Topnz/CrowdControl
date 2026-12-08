namespace CrowdControl.Api.Auth;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string? Issuer { get; set; }
    public string? Audience { get; set; }
    public string? SigningKey { get; set; }
    public int LifetimeMinutes { get; set; } = 120;
}
