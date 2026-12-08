using System.Security.Claims;
using System.Text;
using CrowdControl.Application.SignIn;
using CrowdControl.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CrowdControl.Api.Auth;

/// ITokenIssuer that signs a JWT with HMAC-SHA256 (ID-19). The key is Jwt:SigningKey from user
/// secrets or the environment, never appsettings.json; it is checked and turned into signing
/// credentials once, when the issuer is created. Claims: sub (the username) and
/// must_change_password (for ID-31). The token is signed, not encrypted, so it holds nothing secret.
public class JwtTokenIssuer : ITokenIssuer
{
    private readonly JwtOptions _jwtOptions;
    private readonly TimeProvider _timeProvider;
    private readonly SigningCredentials _signingCredentials;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtTokenIssuer(IOptions<JwtOptions> options, TimeProvider? time = null)
    {
        _jwtOptions = options.Value;
        _timeProvider = time ?? TimeProvider.System;

        if (String.IsNullOrEmpty(_jwtOptions.SigningKey))
        {
            throw new InvalidOperationException("Jwt:SigningKey is missing; set it in user secrets or as the environment variable Jwt__SigningKey");
        }

        SymmetricSecurityKey signingKey = new(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        if (signingKey.KeySize < 256)
        {
            throw new InvalidOperationException("Jwt:SigningKey is too short; HMAC-SHA256 needs at least 32 bytes (256 bits)");
        }
        _signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
    }

    public IssuedToken Issue(Organizer organizer)
    {
        // Read the clock once, so the token's exp and the ExpiresAt sent to the dashboard are the same moment
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime expires = now.AddMinutes(_jwtOptions.LifetimeMinutes);
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, organizer.Username),
            new("must_change_password", organizer.MustChangePassword ? "true" : "false", ClaimValueTypes.Boolean)
        ];
        SecurityTokenDescriptor tokenDescriptor = new()
        {
            Issuer = _jwtOptions.Issuer,
            Audience = _jwtOptions.Audience,
            IssuedAt = now,
            Expires = expires,
            SigningCredentials = _signingCredentials,
            NotBefore = now,
            Subject = new ClaimsIdentity(claims)
        };
        string token = _handler.CreateToken(tokenDescriptor);
        return new IssuedToken(token, expires);
    }
}
