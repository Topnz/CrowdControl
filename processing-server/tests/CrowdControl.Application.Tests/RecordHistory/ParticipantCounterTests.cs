using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// ParticipantCounter counts distinct participants (session IDs) per event within a window, and
/// per zone with the zone's own boundary (ID-25, decision 9), so history stores participants and
/// not positions (CLAUDE.md §1.4).
/// </summary>
public class ParticipantCounterTests
{
    // Two zones side by side, sharing the edge at longitude 12.005, and a point outside both
    private static readonly Boundary ZoneA = Rectangle(55.000, 55.005, 12.000, 12.005);
    private static readonly Boundary ZoneB = Rectangle(55.000, 55.005, 12.005, 12.010);
    private static readonly GeoPoint InA = Point(55.002, 12.002);
    private static readonly GeoPoint InB = Point(55.002, 12.008);
    private static readonly GeoPoint OutsideZones = Point(55.008, 12.002);

    private readonly ParticipantCounter _counter = new ParticipantCounter();
    private readonly Guid _eventId = Guid.NewGuid();

    [Fact]
    public void TakeWindow_SameSessionSeveralTimes_CountsOneParticipant()
    {
        Guid session = Guid.NewGuid();

        _counter.Add(_eventId, session, InA);
        _counter.Add(_eventId, session, InA);
        _counter.Add(_eventId, session, OutsideZones);

        EventWindow window = Assert.Single(_counter.TakeWindow());
        Assert.Equal(1, window.ParticipantCount);
        Assert.Equal(1, window.CountInside(ZoneA));
    }

    [Fact]
    public void TakeWindow_TwoSessions_CountsTwoParticipants()
    {
        _counter.Add(_eventId, Guid.NewGuid(), InA);
        _counter.Add(_eventId, Guid.NewGuid(), OutsideZones);

        EventWindow window = Assert.Single(_counter.TakeWindow());
        Assert.Equal(2, window.ParticipantCount);
        Assert.Equal(1, window.CountInside(ZoneA));
        Assert.Equal(0, window.CountInside(ZoneB));
    }

    [Fact]
    public void CountInside_ParticipantMovesBetweenZones_IsCountedOnceInEventAndOnceInEachZone()
    {
        Guid session = Guid.NewGuid();

        _counter.Add(_eventId, session, InA);
        _counter.Add(_eventId, session, InB);

        EventWindow window = Assert.Single(_counter.TakeWindow());
        Assert.Equal(1, window.ParticipantCount);
        Assert.Equal(1, window.CountInside(ZoneA));
        Assert.Equal(1, window.CountInside(ZoneB));
    }

    [Fact]
    public void CountInside_OnTheEdgeTwoZonesShare_CountsParticipantInBoth()
    {
        _counter.Add(_eventId, Guid.NewGuid(), Point(55.002, 12.005));

        EventWindow window = Assert.Single(_counter.TakeWindow());
        Assert.Equal(1, window.CountInside(ZoneA));
        Assert.Equal(1, window.CountInside(ZoneB));
    }

    [Fact]
    public void TakeWindow_TwoEvents_AreCountedSeparately()
    {
        Guid otherEventId = Guid.NewGuid();

        _counter.Add(_eventId, Guid.NewGuid(), InA);
        _counter.Add(otherEventId, Guid.NewGuid(), InA);
        _counter.Add(otherEventId, Guid.NewGuid(), InA);

        Dictionary<Guid, int> counts = _counter.TakeWindow().ToDictionary(w => w.EventId, w => w.ParticipantCount);
        Assert.Equal(1, counts[_eventId]);
        Assert.Equal(2, counts[otherEventId]);
    }

    [Fact]
    public void TakeWindow_CalledTwice_StartsANewEmptyWindow()
    {
        _counter.Add(_eventId, Guid.NewGuid(), InA);

        _counter.TakeWindow();

        Assert.Empty(_counter.TakeWindow());
    }

    private static GeoPoint Point(double latitude, double longitude) =>
        new GeoPoint { Latitude = latitude, Longitude = longitude };

    private static Boundary Rectangle(double south, double north, double west, double east) => new Boundary(
    [
        Point(south, west),
        Point(south, east),
        Point(north, east),
        Point(north, west)
    ]);
}
