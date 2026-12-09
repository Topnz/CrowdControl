using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CrowdControl.Api.Auth;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string? Issuer { get; set; }
    public string? Audience { get; set; }
    public string? SigningKey { get; set; }
    public int LifetimeMinutes { get; set; } = 120;

    public SecurityKey CreateSigningKey()
    {
        if (String.IsNullOrEmpty(SigningKey))
        {
            throw new InvalidOperationException("Jwt:SigningKey is missing; set it in user secrets or as the environment variable Jwt__SigningKey");
        }

        SymmetricSecurityKey signingKey = new(Encoding.UTF8.GetBytes(SigningKey));
        return signingKey.KeySize >= 256 ? signingKey :
            throw new InvalidOperationException("Jwt:SigningKey is too short; HMAC-SHA256 needs at least 32 bytes (256 bits)");
    }
}
