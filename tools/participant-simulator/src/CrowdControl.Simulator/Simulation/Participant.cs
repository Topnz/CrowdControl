using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// One simulated phone. It walks between the event's zones (the stages) and random spots in the
/// area, stays a while where it arrives, and reports its position with a GPS-like error, so
/// crowds form at the stages as at a real festival. Like the mobile app it has its own random
/// sessionId (ID-16).
/// </summary>
public class Participant
{
    // Walking pace, and a cap so a long send interval does not teleport people across the area
    private const double WalkingMetresPerSecond = 1.2;
    private const double MaxStepMetres = 150;
    // Within this distance the participant has arrived and lingers
    private const double ArrivedMetres = 10;
    // Phone GPS is typically 5-15 m off outdoors (CLAUDE.md §1, Settings' data filtering)
    private const double MinAccuracyMetres = 5;
    private const double MaxAccuracyMetres = 25;
    // Share of new destinations that are a stage rather than a random spot
    private const double StageShare = 0.7;

    private readonly IReadOnlyList<GeoPointDto> _area;
    private readonly IReadOnlyList<IReadOnlyList<GeoPointDto>> _stages;
    private readonly Random _random;
    private GeoPointDto _destination;
    private int _lingerSends;

    /// <summary>The phone's pseudonymous session ID, new for every simulated participant.</summary>
    public Guid SessionId { get; } = Guid.NewGuid();
    /// <summary>Where the participant really is; the reported position adds the GPS error.</summary>
    public GeoPointDto Position { get; private set; }

    /// <summary>Creates a participant at a random place in the area or on a stage.</summary>
    public Participant(IReadOnlyList<GeoPointDto> area, IReadOnlyList<IReadOnlyList<GeoPointDto>> stages, Random random)
    {
        _area = area;
        _stages = stages;
        _random = random;
        Position = ChooseDestination();
        _destination = Position;
        _lingerSends = _random.Next(0, 10);
    }

    /// <summary>
    /// Moves for one send interval: lingers where it is, or walks towards its destination and
    /// picks a new one after arriving.
    /// </summary>
    public void Move(TimeSpan interval)
    {
        if (_lingerSends > 0)
        {
            _lingerSends--;
            // Shuffles a few metres on the spot
            Position = KeepInside(Geo.Move(Position, Jitter(3), Jitter(3)));
            return;
        }

        double step = Math.Min(WalkingMetresPerSecond * interval.TotalSeconds * (0.6 + 0.8 * _random.NextDouble()), MaxStepMetres);
        Position = KeepInside(Geo.StepTowards(Position, _destination, step));
        if (Geo.DistanceMetres(Position, _destination) <= ArrivedMetres)
        {
            // Stays for a while (a concert) before moving on
            _lingerSends = _random.Next(5, 60);
            _destination = ChooseDestination();
        }
    }

    /// <summary>
    /// The position as the phone would report it now: the real position plus an error within the
    /// reported accuracy, kept inside the area so a valid participant is never rejected for it.
    /// </summary>
    public PositionRequestDto Report(Guid eventId, DateTimeOffset now)
    {
        double accuracy = MinAccuracyMetres + _random.NextDouble() * (MaxAccuracyMetres - MinAccuracyMetres);
        GeoPointDto measured = Geo.Move(Position, Jitter(accuracy / 2), Jitter(accuracy / 2));
        if (!Geo.Contains(_area, measured.Latitude, measured.Longitude))
        {
            measured = Position;
        }
        return new PositionRequestDto(SessionId, eventId, measured.Latitude, measured.Longitude, Math.Round(accuracy, 1), now);
    }

    private GeoPointDto ChooseDestination()
    {
        if (_stages.Count > 0 && _random.NextDouble() < StageShare)
        {
            return Geo.RandomPointInside(_stages[_random.Next(_stages.Count)], _random);
        }
        return Geo.RandomPointInside(_area, _random);
    }

    // A step that would leave the area is not taken; the participant heads somewhere else instead
    private GeoPointDto KeepInside(GeoPointDto next)
    {
        if (Geo.Contains(_area, next.Latitude, next.Longitude))
        {
            return next;
        }
        _destination = ChooseDestination();
        return Position;
    }

    private double Jitter(double metres) => (_random.NextDouble() * 2 - 1) * metres;
}
