using CrowdControl.Api.Contracts;
using CrowdControl.Application.SignIn;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrowdControl.Api.Controllers;

/// <summary>POST /auth/login (ID-19): gives the dashboard a JWT. 401 for a wrong username or password.</summary>
[AllowAnonymous]
[ApiController]
[Route("auth")]
public class AuthController(SignInService signInService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto loginRequestDto, CancellationToken ct)
    {
        SignedIn? signedIn = await signInService.SignInAsync(loginRequestDto.Username, loginRequestDto.Password, ct);
        // Same answer for both, so it does not reveal which usernames exist
        if (signedIn is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Wrong username or password");
        }

        return Ok(signedIn.ToDto());
    }
}
