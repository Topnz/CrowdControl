using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>The dashboard's signed-in session (ID-19): valid until the token's expiry.</summary>
public class SignInSessionTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void From_KeepsTheTrimmedUsernameTokenAndFlags()
    {
        LoginResponseDto response = new() { Token = "abc", ExpiresAt = Now.AddHours(2), MustChangePassword = true };

        SignInSession session = SignInSession.From("  organizer ", response);

        Assert.Equal("organizer", session.Username);
        Assert.Equal("abc", session.Token);
        Assert.Equal(Now.AddHours(2), session.ExpiresAtUtc);
        Assert.True(session.MustChangePassword);
    }

    [Fact]
    public void IsValidAt_BeforeExpiry_IsTrue()
    {
        Assert.True(Session(Now.AddMinutes(1)).IsValidAt(Now));
    }

    [Fact]
    public void IsValidAt_AtOrAfterExpiry_IsFalse()
    {
        Assert.False(Session(Now).IsValidAt(Now));
        Assert.False(Session(Now.AddSeconds(-1)).IsValidAt(Now));
    }

    [Fact]
    public void IsValidAt_WithoutToken_IsFalse()
    {
        Assert.False((Session(Now.AddHours(1)) with { Token = "" }).IsValidAt(Now));
    }

    // An expiry without a kind (e.g. read back from storage) counts as UTC, not local time
    [Fact]
    public void IsValidAt_ExpiryWithoutKind_IsReadAsUtc()
    {
        DateTime unspecified = DateTime.SpecifyKind(Now.AddMinutes(1), DateTimeKind.Unspecified);

        Assert.True(Session(unspecified).IsValidAt(Now));
        Assert.False(Session(unspecified).IsValidAt(Now.AddMinutes(2)));
    }

    private static SignInSession Session(DateTime expiresAt) => new("organizer", "token", expiresAt, false);
}
