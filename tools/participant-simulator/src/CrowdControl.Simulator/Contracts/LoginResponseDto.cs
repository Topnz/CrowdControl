namespace CrowdControl.Simulator.Contracts;

/// <summary>The answer to POST /auth/login (ID-19), written by hand against contracts/schemas/rest/LoginResponse.v1.json.</summary>
public record LoginResponseDto(string Token, DateTimeOffset ExpiresAt, bool MustChangePassword);
