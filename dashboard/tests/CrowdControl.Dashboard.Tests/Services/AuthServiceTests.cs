using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Services;

namespace CrowdControl.Dashboard.Tests.Services;

/// <summary>
/// Signing in (ID-19), the reminder to change the given password (ID-31), changing it (ID-30) and
/// signing out (ID-32), through <see cref="AuthService"/> with <see cref="FakeAuthApi"/>, which
/// accepts any password for "organizer" until it is changed.
/// </summary>
public class AuthServiceTests
{
    private const string NewPassword = "my-own-password";

    private readonly FakeSessionStorage _storage = new FakeSessionStorage();
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _auth = new AuthService(new FakeAuthApi(), new SessionStore(_storage));
    }

    [Fact]
    public async Task Login_RightUsername_IsSignedInAndRaisesSessionChanged()
    {
        int changes = 0;
        _auth.SessionChanged += () => changes++;

        Assert.True(await _auth.Login(" organizer ", "given-password"));

        Assert.True(await _auth.IsSignedIn());
        Assert.Equal("organizer", await _auth.GetUsernameAsync());
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task Login_UnknownUsername_ReturnsFalseAndStaysSignedOut()
    {
        Assert.False(await _auth.Login("someone-else", "given-password"));

        Assert.False(await _auth.IsSignedIn());
        Assert.Empty(_storage.Items);
    }

    [Fact]
    public async Task MustChangePassword_IsTrueAfterTheFirstLogin_AndFalseAfterTheChange()
    {
        await _auth.Login(FakeAuthApi.Username, "given-password");
        Assert.True(await _auth.MustChangePasswordAsync());

        Assert.True(await _auth.ChangePasswordAsync("given-password", NewPassword));

        Assert.False(await _auth.MustChangePasswordAsync());
        Assert.True(await _auth.IsSignedIn());
    }

    [Fact]
    public async Task ChangePasswordAsync_RaisesSessionChanged()
    {
        await _auth.Login(FakeAuthApi.Username, "given-password");
        int changes = 0;
        _auth.SessionChanged += () => changes++;

        await _auth.ChangePasswordAsync("given-password", NewPassword);

        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task ChangePasswordAsync_NotSignedIn_ReturnsFalse()
    {
        Assert.False(await _auth.ChangePasswordAsync("given-password", NewPassword));
    }

    [Fact]
    public async Task ChangePasswordAsync_TooShortNewPassword_ThrowsAndKeepsTheReminder()
    {
        await _auth.Login(FakeAuthApi.Username, "given-password");

        await Assert.ThrowsAsync<ApiValidationException>(() => _auth.ChangePasswordAsync("given-password", "short"));

        Assert.True(await _auth.MustChangePasswordAsync());
    }

    [Fact]
    public async Task SignOutAsync_ForgetsTheSession()
    {
        await _auth.Login(FakeAuthApi.Username, "given-password");

        await _auth.SignOutAsync();

        Assert.False(await _auth.IsSignedIn());
        Assert.Null(await _auth.GetUsernameAsync());
        Assert.False(await _auth.MustChangePasswordAsync());
    }
}
