namespace CrowdControl.Domain.Tests;

/// <summary>
/// Changing the password (ID-30): the rule of at least 10 characters, the stored hash, and the
/// end of the demand to change it at first login (ID-31).
/// </summary>
public class OrganizerTests
{
    private static string FakeHash(string password) => $"hash:{password}";

    [Fact]
    public void ChangePassword_ValidPassword_StoresItsHash()
    {
        Organizer organizer = NewOrganizer();

        organizer.ChangePassword("a-new-password", FakeHash);

        Assert.Equal("hash:a-new-password", organizer.PasswordHash);
    }

    [Fact]
    public void ChangePassword_ValidPassword_ClearsMustChangePassword()
    {
        Organizer organizer = NewOrganizer();

        organizer.ChangePassword("a-new-password", FakeHash);

        Assert.False(organizer.MustChangePassword);
    }

    [Fact]
    public void ChangePassword_ExactlyMinLength_IsAccepted()
    {
        Organizer organizer = NewOrganizer();
        string password = new('x', Organizer.MinPasswordLength);

        organizer.ChangePassword(password, FakeHash);

        Assert.Equal($"hash:{password}", organizer.PasswordHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123456789")]
    [InlineData(null)]
    public void ChangePassword_TooShort_ThrowsAndKeepsTheOldPassword(string? password)
    {
        Organizer organizer = NewOrganizer();

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => organizer.ChangePassword(password!, FakeHash));

        Assert.Equal("newPassword", exception.ParamName);
        Assert.Equal("old-hash", organizer.PasswordHash);
        Assert.True(organizer.MustChangePassword);
    }

    [Fact]
    public void MinPasswordLength_IsTen()
    {
        // The contract (ChangePasswordRequest.v1.json) and the dashboard's Settings page say 10
        Assert.Equal(10, Organizer.MinPasswordLength);
    }

    private static Organizer NewOrganizer() => new()
    {
        Username = "organizer",
        PasswordHash = "old-hash",
        MustChangePassword = true,
    };
}
