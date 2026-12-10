namespace CrowdControl.Application.SignIn;

/// <summary>
/// An account to create at startup: its username and the password it starts with (ID-19).
/// </summary>
public record InitialAccount(string Username, string InitialPassword);
