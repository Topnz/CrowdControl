using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

/// <summary>
/// The port that issues the token a signed-in organizer sends with every call (ID-19).
/// </summary>
public interface ITokenIssuer
{
    /// <summary>A token for the organizer, with the claims sub and must_change_password.</summary>
    IssuedToken Issue(Organizer organizer);
}