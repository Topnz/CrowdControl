using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// One simulated phone. A participant with a home zone (<see cref="CrowdPlan"/>) walks into the
/// zone when the zone's profile wants it there and out to a spot nearby when it does not, and
/// moves around inside the zone in between; a roamer walks between the zones without a capacity
/// and free spots. Either way it walks at a person's pace, stays a while where it arrives, and
/// reports its position with a GPS-like error. Like the mobile app it has its own random
/// sessionId (ID-16), and a new one when it shares again after a pause (<see cref="Churn"/>).
/// </summary>
public class Participant
{
    // Walking pace, and a cap so a long send interval does not teleport people across the area
    private const double WalkingMetresPerSecond = 1.2;
    private const double MaxStepMetres = 150;
    // Within this distance the participant has arrived and lingers
    private const double ArrivedMetres = 10;
    // Shuffling on the spot while lingering, around the spot it arrived at (so it never drifts away)
    private const double ShuffleMetres = 3;
    // Phone GPS is typically 5-15 m off outdoors (CLAUDE.md §1, Settings' data filtering)
    private const double MinAccuracyMetres = 5;
    private const double MaxAccuracyMetres = 25;

    private readonly CrowdPlan _plan;
    private readonly ZonePlan? _home;
    private readonly int _rank;
    private readonly Random _random;
    private bool _wantedHome;
    private GeoPointDto _destination;
    // Where it arrived last; it shuffles around this spot while it lingers
    private GeoPointDto _restingAt;
    private int _lingerSends;
    // Set while the phone is not sharing: the time into the run when it shares again
    private TimeSpan? _awayUntil;

    /// <summary>
    /// Creates a participant where the plan wants it <paramref name="elapsed"/> into the run.
    /// </summary>
    /// <param name="plan">The event's plan.</param>
    /// <param name="home">The participant's home zone, or null for a roamer.</param>
    /// <param name="rank">
    /// Its place among the home zone's participants: the zone wants the first
    /// <see cref="ZonePlan.HomeAt"/> of them.
    /// </param>
    public Participant(CrowdPlan plan, ZonePlan? home, int rank, Random random, TimeSpan elapsed)
    {
        _plan = plan;
        _home = home;
        _rank = rank;
        _random = random;
        _wantedHome = home is not null && rank < home.HomeAt(elapsed);
        Position = NextDestination();
        _destination = Position;
        _restingAt = Position;
        _lingerSends = _random.Next(0, 10);
        // Some phones are away from the start, as they would be at any other moment
        if (plan.Churn is { } churn && _random.NextDouble() < churn.AwayAt(elapsed))
        {
            _awayUntil = elapsed + churn.PauseLength(_random) * _random.NextDouble();
        }
    }

    /// <summary>
    /// The phone's pseudonymous session ID, new for every simulated participant and every time it
    /// shares again after a pause.
    /// </summary>
    public Guid SessionId { get; private set; } = Guid.NewGuid();
    /// <summary>True while the phone is not sharing (Churn).</summary>
    public bool IsAway => _awayUntil is not null;
    /// <summary>Where the participant really is; the reported position adds the GPS error.</summary>
    public GeoPointDto Position { get; private set; }
    /// <summary>The participant's home zone, or null for a roamer.</summary>
    public ZonePlan? Home => _home;

    /// <summary>
    /// Moves for one send interval, <paramref name="elapsed"/> into the run: turns round when its
    /// zone wants it in or out, else lingers where it is, or walks towards its destination and
    /// picks a new one after arriving.
    /// </summary>
    public void Move(TimeSpan interval, TimeSpan elapsed)
    {
        if (_home is not null)
        {
            bool wanted = _rank < _home.HomeAt(elapsed);
            if (wanted != _wantedHome)
            {
                _wantedHome = wanted;
                _destination = NextDestination();
                _lingerSends = 0;
            }
        }

        if (_lingerSends > 0)
        {
            _lingerSends--;
            Position = KeepInside(Geo.Move(_restingAt, Jitter(ShuffleMetres), Jitter(ShuffleMetres)));
            return;
        }

        double step = Math.Min(WalkingMetresPerSecond * interval.TotalSeconds * (0.6 + 0.8 * _random.NextDouble()), MaxStepMetres);
        Position = KeepInside(Geo.StepTowards(Position, _destination, step));
        if (Geo.DistanceMetres(Position, _destination) <= ArrivedMetres)
        {
            // Stays for a while (a concert, a queue) before moving on
            _restingAt = Position;
            _lingerSends = _random.Next(5, 60);
            _destination = _home is not null && _wantedHome ? _plan.HomeSpot(_home, _random, near: Position) : NextDestination();
        }
    }

    /// <summary>
    /// Whether the phone sends at this send, <paramref name="elapsed"/> into the run: not while it
    /// is away; when the pause is over it shares again with a new sessionId; and now and then it
    /// stops for a while or misses one send. Always true without churn.
    /// </summary>
    public bool Shares(TimeSpan elapsed, TimeSpan interval)
    {
        if (_plan.Churn is not { } churn)
        {
            return true;
        }
        if (_awayUntil is { } until)
        {
            if (elapsed < until)
            {
                return false;
            }
            // Consents again in the app, which gives a new session (app.js)
            _awayUntil = null;
            SessionId = Guid.NewGuid();
            return true;
        }
        if (_random.NextDouble() < churn.StopChance(elapsed, interval))
        {
            _awayUntil = elapsed + churn.PauseLength(_random);
            return false;
        }
        return _random.NextDouble() >= Churn.MissedSendShare;
    }

    /// <summary>
    /// The position as the phone would report it now: the real position plus an error within the
    /// reported accuracy, kept inside the area so a valid participant is never rejected for it.
    /// </summary>
    public PositionRequestDto Report(Guid eventId, DateTimeOffset now)
    {
        double accuracy = MinAccuracyMetres + _random.NextDouble() * (MaxAccuracyMetres - MinAccuracyMetres);
        GeoPointDto measured = Geo.Move(Position, Jitter(accuracy / 2), Jitter(accuracy / 2));
        if (!_plan.InArea(measured))
        {
            measured = Position;
        }
        return new PositionRequestDto(SessionId, eventId, measured.Latitude, measured.Longitude, Math.Round(accuracy, 1), now);
    }

    private GeoPointDto NextDestination() => _home switch
    {
        null => _plan.RoamSpot(_random),
        _ when _wantedHome => _plan.HomeSpot(_home, _random),
        _ => _plan.AwaySpot(_home, _random)
    };

    // A step that would leave the area is not taken; the participant heads somewhere else instead
    private GeoPointDto KeepInside(GeoPointDto next)
    {
        if (_plan.InArea(next))
        {
            return next;
        }
        _destination = NextDestination();
        return Position;
    }

    private double Jitter(double metres) => (_random.NextDouble() * 2 - 1) * metres;
}
