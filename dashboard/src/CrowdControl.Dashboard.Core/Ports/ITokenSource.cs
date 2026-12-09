namespace CrowdControl.Dashboard.Core.Ports;

public interface ITokenSource
{
    Task<string?> GetTokenAsync();
}