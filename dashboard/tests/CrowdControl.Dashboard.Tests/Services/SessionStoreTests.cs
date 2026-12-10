using CrowdControl.Dashboard.Core.State;
using CrowdControl.Dashboard.Services;

namespace CrowdControl.Dashboard.Tests.Services;

/// <summary>
/// The sign-in session lives in sessionStorage under "cc-session" (ID-19); signing out removes it
/// and tells the services that must stop (ID-32).
/// </summary>
public class SessionStoreTests
{
    private readonly FakeSessionStorage _storage = new FakeSessionStorage();

    [Fact]
    public async Task SaveAsync_ThenGetAsync_ReturnsTheSessionAndItsToken()
    {
        SessionStore store = new SessionStore(_storage);
        SignInSession session = new SignInSession("organizer", "token-1", DateTime.UtcNow.AddHours(2), MustChangePassword: true);

        await store.SaveAsync(session);

        Assert.Equal(session, await store.GetAsync());
        Assert.Equal("token-1", await store.GetTokenAsync());
        Assert.True(_storage.Items.ContainsKey("cc-session"));
    }

    [Fact]
    public async Task GetAsync_ExpiredSession_IsSignedOut()
    {
        SessionStore store = new SessionStore(_storage);
        await store.SaveAsync(new SignInSession("organizer", "token-1", DateTime.UtcNow.AddMinutes(-1), MustChangePassword: false));

        Assert.Null(await store.GetAsync());
        Assert.Null(await store.GetTokenAsync());
    }

    [Fact]
    public async Task GetAsync_UnreadableValue_IsSignedOut()
    {
        SessionStore store = new SessionStore(_storage);
        _storage.Put("cc-session", "not json");

        Assert.Null(await store.GetAsync());
    }

    [Fact]
    public async Task GetAsync_NothingStored_IsSignedOut()
    {
        Assert.Null(await new SessionStore(_storage).GetAsync());
    }

    [Fact]
    public async Task ClearAsync_RemovesTheSessionAndThenRaisesCleared()
    {
        SessionStore store = new SessionStore(_storage);
        await store.SaveAsync(new SignInSession("organizer", "token-1", DateTime.UtcNow.AddHours(2), MustChangePassword: false));
        bool storedWhenCleared = true;
        store.Cleared += () =>
        {
            storedWhenCleared = _storage.Items.ContainsKey("cc-session");
            return Task.CompletedTask;
        };

        await store.ClearAsync();

        Assert.False(storedWhenCleared);
        Assert.Null(await store.GetAsync());
    }
}
