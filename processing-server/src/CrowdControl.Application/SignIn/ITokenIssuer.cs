using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

public interface ITokenIssuer
{
    IssuedToken Issue(Organizer organizer);
}