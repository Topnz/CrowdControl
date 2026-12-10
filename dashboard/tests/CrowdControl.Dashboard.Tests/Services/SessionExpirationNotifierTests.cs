using CrowdControl.Dashboard.Core.State;
using CrowdControl.Dashboard.Services;

namespace CrowdControl.Dashboard.Tests.Services;

/// <summary>
/// When the Api answers 401 to a call with a token (ID-19), the session is forgotten and Sign In
/// opens with a way back to the page the organizer was on.
/// </summary>
public class SessionExpirationNotifierTests
{
    [Fact]
    public async Task OnTokenExpiredAsync_ForgetsTheSessionAndOpensSignInWithTheReturnUrl()
    {
        FakeSessionStorage storage = new FakeSessionStorage();
        SessionStore sessions = new SessionStore(storage);
        await sessions.SaveAsync(new SignInSession("organizer", "token-1", DateTime.UtcNow.AddHours(2), MustChangePassword: false));
        TestNavigationManager navigation = new TestNavigationManager("http://localhost:5111/settings");

        await new SessionExpirationNotifier(navigation, sessions).OnTokenExpiredAsync();

        Assert.Null(await sessions.GetAsync());
        Assert.Equal(ReturnUrls.SignInFor("settings"), navigation.LastNavigation);
    }
}
