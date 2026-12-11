using CrowdControl.Application.SignIn;
using CrowdControl.Domain;
using Microsoft.AspNetCore.Identity;

namespace CrowdControl.Api.Auth;

/// <summary>
/// IPasswordHasher with ASP.NET Core's PasswordHasher (PBKDF2, random salt per hash). The user parameter is
/// not used by the default implementation, so null! is passed.
/// </summary>
public class AspNetPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<Organizer> _passwordHasher = new();

    /// <inheritdoc />
    public string Hash(string password)
    {
        return _passwordHasher.HashPassword(null!, password);
    }

    /// <inheritdoc />
    public bool Verify(string hash, string password)
    {
        // SuccessRehashNeeded is also a match: the password is right, only the hash is older
        return _passwordHasher.VerifyHashedPassword(null!, hash, password)
               != PasswordVerificationResult.Failed;
    }
}
