using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

public class LoginRequestDto
{
    [Required]
    public string Username { get; set; }
    [Required]
    public string Password { get; set; }
}
