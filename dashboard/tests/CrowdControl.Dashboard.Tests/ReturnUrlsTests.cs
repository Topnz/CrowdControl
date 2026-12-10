using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// Sign In returns to the page that sent the organizer there (ID-19), but never to another site.
/// </summary>
public class ReturnUrlsTests
{
    [Fact]
    public void SignInFor_APage_CarriesItAsLocalPath()
    {
        Assert.Equal("sign-in?returnUrl=%2Fevents%2F123%3Ffeed%3Dreal", ReturnUrls.SignInFor("events/123?feed=real"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("sign-in")]
    [InlineData("sign-in?returnUrl=%2Fsettings")]
    public void SignInFor_HomeOrSignIn_HasNoReturnUrl(string path)
    {
        Assert.Equal("sign-in", ReturnUrls.SignInFor(path));
    }

    [Fact]
    public void AfterSignIn_LocalPath_OpensIt()
    {
        Assert.Equal("events/123?feed=real", ReturnUrls.AfterSignIn("/events/123?feed=real"));
    }

    // The round trip: what SignInFor puts in the address comes back as the same page
    [Fact]
    public void AfterSignIn_OfSignInFor_IsThePageAgain()
    {
        string signIn = ReturnUrls.SignInFor("settings");
        string returnUrl = Uri.UnescapeDataString(signIn["sign-in?returnUrl=".Length..]);

        Assert.Equal("settings", ReturnUrls.AfterSignIn(returnUrl));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("events/123")]
    [InlineData("/sign-in")]
    public void AfterSignIn_AnythingElse_OpensHome(string? returnUrl)
    {
        Assert.Equal("", ReturnUrls.AfterSignIn(returnUrl));
    }

    // ID-31: with the password they were given, the organizer is sent to Settings, whatever they asked for
    [Theory]
    [InlineData("/events/123?feed=real")]
    [InlineData(null)]
    [InlineData("https://evil.example")]
    public void AfterSignIn_MustChangePassword_OpensSettings(string? returnUrl)
    {
        Assert.Equal("settings", ReturnUrls.AfterSignIn(returnUrl, mustChangePassword: true));
    }

    [Fact]
    public void AfterSignIn_PasswordChangedAlready_OpensTheReturnUrl()
    {
        Assert.Equal("events/123", ReturnUrls.AfterSignIn("/events/123", mustChangePassword: false));
    }
}
