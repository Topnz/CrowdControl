using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CrowdControl.Api.Auth;

/// <summary>
/// The settings in the configuration section Jwt (ID-19); the signing key comes from user secrets or the
/// environment only.
/// </summary>
public class JwtOptions
{
    /// <summary>The configuration section the options are read from.</summary>
    public const string Section = "Jwt";
    /// <summary>The token's iss claim, checked when a token is validated.</summary>
    public string? Issuer { get; set; }
    /// <summary>The token's aud claim, checked when a token is validated.</summary>
    public string? Audience { get; set; }
    /// <summary>The HMAC-SHA256 key, at least 32 bytes; never in appsettings.json or git.</summary>
    public string? SigningKey { get; set; }
    /// <summary>How long a token is valid; 120 minutes unless configured.</summary>
    public int LifetimeMinutes { get; set; } = 120;

    /// <summary>
    /// The key that signs and validates tokens.
    /// Throws InvalidOperationException when SigningKey is missing or shorter than 32 bytes, so the Api does
    /// not start without a usable key.
    /// </summary>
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
