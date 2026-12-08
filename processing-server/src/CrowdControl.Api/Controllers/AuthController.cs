using CrowdControl.Api.Contracts;
using CrowdControl.Application.SignIn;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrowdControl.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("auth")]
public class AuthController(SignInService signInService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto loginRequestDto, CancellationToken ct = default)
    {
        SignedIn? signedIn = await signInService.SignInAsync(loginRequestDto.Username, loginRequestDto.Password, ct);
        if (signedIn == null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Wrong username or password");
        }

        return Ok(signedIn.ToDto());
    }
}
