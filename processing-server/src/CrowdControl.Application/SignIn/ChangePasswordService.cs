using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

/// <summary>
/// Changes the signed-in organizer's password (ID-30). The new token it gives has
/// MustChangePassword = false, so it also ends the reminder to change the given password (ID-31).
/// </summary>
public class ChangePasswordService(IOrganizerRepository organizerRepository, IPasswordHasher passwordHasher, ITokenIssuer tokenIssuer)
{
    /// <summary>
    /// <paramref name="username"/> is the signed-in organizer (the token's sub). Null if the
    /// current password is wrong, or if the account no longer exists; nothing is changed then.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The new password breaks the rule in <see cref="Organizer.ChangePassword"/> (ParamName "newPassword").
    /// </exception>
    public async Task<SignedIn?> ChangePasswordAsync(string username, string currentPassword, string newPassword, CancellationToken ct)
    {
        Organizer? organizer = await organizerRepository.GetByUsernameAsync(username, ct);
        if (organizer is null || !passwordHasher.Verify(organizer.PasswordHash, currentPassword))
            return null;

        organizer.ChangePassword(newPassword, passwordHasher.Hash);
        await organizerRepository.UpdateAsync(organizer, ct);

        IssuedToken issuedToken = tokenIssuer.Issue(organizer);
        return new SignedIn(issuedToken.Token, issuedToken.ExpiresAt, organizer.MustChangePassword);
    }
}
