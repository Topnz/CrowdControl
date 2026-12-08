using CrowdControl.Api.Contracts;
using CrowdControl.Application.SignIn;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrowdControl.Api.Controllers;

/// <summary>
/// Signs the organizer in (ID-19): POST /auth/login gives a JWT for the dashboard. Follows
/// contracts/openapi/processing-api.yaml. Open to everyone, since this is where the token comes
/// from; every other endpoint except GET /events/active requires it.
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("auth")]
public class AuthController(SignInService signInService) : ControllerBase
{
    /// <summary>
    /// 200 with the token, 401 for a wrong username or password, and 400 (from [ApiController])
    /// when a field is missing or empty.
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto loginRequestDto, CancellationToken ct)
    {
        SignedIn? signedIn = await signInService.SignInAsync(loginRequestDto.Username, loginRequestDto.Password, ct);
        // The same answer for an unknown username and a wrong password, so the response does not
        // reveal which usernames exist
        if (signedIn is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Wrong username or password");
        }

        return Ok(signedIn.ToDto());
    }
}
