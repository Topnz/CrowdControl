using CrowdControl.Api.Auth;
using CrowdControl.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>ID-19: the token's claims and lifetime, and the signing key's checks.</summary>
public class JwtTokenIssuerTests
{
    private const string Key = "test-signing-key-for-unit-tests-only-0123456789";
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Issue_GivesTheUsernameMustChangePasswordAndTheLifetime()
    {
        JwtTokenIssuer issuer = new(Options.Create(new JwtOptions { SigningKey = Key, LifetimeMinutes = 30 }), new FixedTime(Now));

        var issued = issuer.Issue(new Organizer { Username = "organizer", PasswordHash = "unused", MustChangePassword = true });

        JsonWebToken token = new(issued.Token);
        Assert.Equal("organizer", token.Subject);
        Assert.Equal("true", token.GetClaim("must_change_password").Value);
        Assert.Equal(Now.UtcDateTime.AddMinutes(30), issued.ExpiresAt);
        Assert.Equal(DateTimeKind.Utc, issued.ExpiresAt.Kind);
        // The token's exp is the same moment as the ExpiresAt the dashboard gets
        Assert.Equal(issued.ExpiresAt, token.ValidTo);
    }

    [Fact]
    public void Issue_PasswordAlreadyChanged_ClaimIsFalse()
    {
        JwtTokenIssuer issuer = new(Options.Create(new JwtOptions { SigningKey = Key }), new FixedTime(Now));

        var issued = issuer.Issue(new Organizer { Username = "organizer", PasswordHash = "unused" });

        Assert.Equal("false", new JsonWebToken(issued.Token).GetClaim("must_change_password").Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("only-31-bytes-long-0123456789ab")]
    public void Create_MissingOrShortKey_Throws(string? key)
    {
        Assert.Throws<InvalidOperationException>(() =>
            new JwtTokenIssuer(Options.Create(new JwtOptions { SigningKey = key })));
    }

    // 32 bytes (256 bits) is the shortest key HMAC-SHA256 accepts; 31 bytes is rejected above
    [Fact]
    public void Create_KeyOfExactly32Bytes_IssuesATokenWithIt()
    {
        JwtTokenIssuer issuer = new(Options.Create(new JwtOptions { SigningKey = "exactly-32-bytes-long-0123456789" }), new FixedTime(Now));

        var issued = issuer.Issue(new Organizer { Username = "organizer", PasswordHash = "unused" });

        Assert.False(string.IsNullOrEmpty(issued.Token));
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
