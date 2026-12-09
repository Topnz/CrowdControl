namespace CrowdControl.Simulator.Contracts;

/// <summary>The body of POST /auth/login (ID-19), written by hand against contracts/schemas/rest/LoginRequest.v1.json.</summary>
public record LoginRequestDto(string Username, string Password);
