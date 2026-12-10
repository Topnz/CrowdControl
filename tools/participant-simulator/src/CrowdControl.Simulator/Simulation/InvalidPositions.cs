using System.Net;
using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>The kinds of invalid positions the simulator sends, each hitting one check.</summary>
public enum InvalidKind
{
    // Outside the event's area: ingestion rejects it (422, ID-41)
    OutsideArea,
    // A participant's position sent again at once: ingestion's rate limit rejects it (429, ID-28)
    RepeatedAtOnce,
    // Accuracy worse than 50 m: ingestion accepts it, processing-server drops it before counting (ID-40)
    Inaccurate,
    // A timestamp before the event started: ingestion rejects it (422, ID-41)
    BeforeStart
}

/// <summary>
/// Builds invalid positions from a valid one. Apart from <see cref="InvalidKind.RepeatedAtOnce"/>,
/// each gets a new sessionId, so the valid participants' rate limit is not used up and nothing
/// adds a participant to the counts.
/// </summary>
public static class InvalidPositions
{
    public const double InaccurateMetres = 80;
    private const double OutsideMetres = 200;

    /// <summary>Every kind of invalid position.</summary>
    public static IReadOnlyList<InvalidKind> Kinds { get; } = Enum.GetValues<InvalidKind>();

    /// <summary>What ingestion should answer.</summary>
    public static HttpStatusCode ExpectedStatus(InvalidKind kind) => kind switch
    {
        InvalidKind.OutsideArea => HttpStatusCode.UnprocessableEntity,
        InvalidKind.RepeatedAtOnce => HttpStatusCode.TooManyRequests,
        InvalidKind.Inaccurate => HttpStatusCode.Accepted,
        InvalidKind.BeforeStart => HttpStatusCode.UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>A short name for the kind, for the simulator's report.</summary>
    public static string Label(InvalidKind kind) => kind switch
    {
        InvalidKind.OutsideArea => "outside",
        InvalidKind.RepeatedAtOnce => "repeated",
        InvalidKind.Inaccurate => "inaccurate",
        InvalidKind.BeforeStart => "before start",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>An invalid position of the given kind, made from a valid one.</summary>
    /// <param name="valid">The position a participant has just sent.</param>
    /// <param name="eventStart">The event's start time, from ingestion.</param>
    public static PositionRequestDto Build(InvalidKind kind, PositionRequestDto valid, DateTimeOffset eventStart,
        IReadOnlyList<GeoPointDto> area)
    {
        switch (kind)
        {
            case InvalidKind.RepeatedAtOnce:
                return valid;
            case InvalidKind.OutsideArea:
                // North of the area's northernmost corner, so outside whatever its shape
                GeoPointDto north = area.MaxBy(point => point.Latitude)!;
                GeoPointDto outside = Geo.Move(north, OutsideMetres, 0);
                return valid with { SessionId = Guid.NewGuid(), Latitude = outside.Latitude, Longitude = outside.Longitude };
            case InvalidKind.Inaccurate:
                return valid with { SessionId = Guid.NewGuid(), Accuracy = InaccurateMetres };
            case InvalidKind.BeforeStart:
                return valid with { SessionId = Guid.NewGuid(), Timestamp = eventStart - TimeSpan.FromHours(1) };
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
