using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

using System.Security.Claims;

using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CrowdControl.Dashboard.Adapters;


public class FakeAuthApi : IAuthApi
{
    public FakeAuthApi()
    {
        
    }

    public async Task<LoginResponseDto> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        SignedIn? signedIn = await SignInAsync(request.Username, request.Password, cancellationToken);
        if (signedIn == null)
        {
            throw new UnauthorizedAccessException();
        }

        return new LoginResponseDto{Token = signedIn.Token, ExpiresAt= signedIn.ExpiresAt, MustChangePassword=signedIn.MustChangePassword};
    }

    /// Null if the username or password is wrong; the caller cannot tell which.
    private async Task<SignedIn?> SignInAsync(string username, string password, CancellationToken ct)
    {

        if(username == "organizer")
        {
            Organizer organizer = new Organizer{Username = "organizer", PasswordHash = "1234", MustChangePassword = true};
            IssuedToken issuedToken = Issue(organizer);
            return new SignedIn(issuedToken.Token, issuedToken.ExpiresAt, organizer.MustChangePassword);
        }
        return null;
    }


    public IssuedToken Issue(Organizer organizer)
    {
        TimeProvider _timeProvider = TimeProvider.System;
        
        JwtOptions _jwtOptions = new()
        {
            Issuer = "CrowdControl.Fake",
            Audience = "CrowdControl.Dashboard",
            SigningKey = "FakeOnly_SecretKey_Jeg_Kan_Godt_Se_Dig",
            LifetimeMinutes = 120
        };;

        SymmetricSecurityKey signingKey = new(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        if (signingKey.KeySize < 256)
        {
            throw new InvalidOperationException("Jwt:SigningKey is too short; HMAC-SHA256 needs at least 32 bytes (256 bits)");
        }
        SigningCredentials _signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        JsonWebTokenHandler _handler = new();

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

public record SignedIn(string Token, DateTime ExpiresAt, bool MustChangePassword);

public record IssuedToken(string Token, DateTime ExpiresAt);

public class Organizer
{
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public bool MustChangePassword { get; set; }
}

public class JwtOptions
{
    public const string Section = "Jwt";
    public string? Issuer { get; set; }
    public string? Audience { get; set; }
    public string? SigningKey { get; set; }
    public int LifetimeMinutes { get; set; } = 120;
}
