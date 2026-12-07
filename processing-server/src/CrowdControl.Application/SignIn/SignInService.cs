using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

public class SignInService(IOrganizerRepository organizerRepository, IPasswordHasher passwordHasher, ITokenIssuer tokenIssuer)
{
    // A hash no password can match, verified when the username is unknown, so that answer takes as
    // long as a wrong password and the response time does not reveal which usernames exist.
    // Made once (hashing is slow on purpose) and shared, since the service is created per request.
    private static string? _unknownUserHash;

    /// Null if the username or password is wrong; the caller cannot tell which.
    public async Task<SignedIn?> SignInAsync(string username, string password, CancellationToken ct)
    {
        Organizer? organizer = await organizerRepository.GetByUsernameAsync(username, ct);
        if (organizer is null)
        {
            _unknownUserHash ??= passwordHasher.Hash(Guid.NewGuid().ToString());
            passwordHasher.Verify(_unknownUserHash, password);
            return null;
        }

        if (!passwordHasher.Verify(organizer.PasswordHash, password))
            return null;

        IssuedToken issuedToken = tokenIssuer.Issue(organizer);

        return new SignedIn(issuedToken.Token, issuedToken.ExpiresAt, organizer.MustChangePassword);
    }
}
