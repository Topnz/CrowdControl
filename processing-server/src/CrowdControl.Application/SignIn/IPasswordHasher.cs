namespace CrowdControl.Application.SignIn;

/// <summary>
/// The port that hashes and checks passwords, so the domain does not depend on how it is done.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>A salted hash of the password, safe to store.</summary>
    string Hash(string password);
    /// <summary>True if the password matches the stored hash.</summary>
    bool Verify(string hash, string password);
}