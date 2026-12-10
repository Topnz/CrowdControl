namespace CrowdControl.Application;

/// <summary>
/// In-port: called by the messaging adapter for each position on the positions queue.
/// The message is only acked once HandleAsync has finished.
/// </summary>
public interface IReceivePositionUseCase
{
    /// <summary>
    /// Counts the position in the live overview, unless its accuracy is above 50 m (ID-40).
    /// </summary>
    Task HandleAsync(PositionReceived position, CancellationToken ct);
}
