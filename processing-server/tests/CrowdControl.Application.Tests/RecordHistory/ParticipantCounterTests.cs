using CrowdControl.Application.RecordHistory;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// ParticipantCounter counts distinct participants (session IDs) per event and zone within a
/// window, so history stores participants and not positions (CLAUDE.md §1.4).
/// </summary>
public class ParticipantCounterTests
{
    private readonly ParticipantCounter _counter = new ParticipantCounter();
    private readonly Guid _eventId = Guid.NewGuid();

    [Fact]
    public void TakeCounts_SameSessionSeveralTimes_CountsOneParticipant()
    {
        Guid session = Guid.NewGuid();

        _counter.Add(_eventId, session, []);
        _counter.Add(_eventId, session, []);
        _counter.Add(_eventId, session, []);

        EventParticipantCount count = Assert.Single(_counter.TakeCounts());
        Assert.Equal(1, count.ParticipantCount);
    }

    [Fact]
    public void TakeCounts_TwoSessions_CountsTwoParticipants()
    {
        _counter.Add(_eventId, Guid.NewGuid(), []);
        _counter.Add(_eventId, Guid.NewGuid(), []);

        Assert.Equal(2, Assert.Single(_counter.TakeCounts()).ParticipantCount);
    }

    [Fact]
    public void TakeCounts_ParticipantMovesBetweenZones_IsCountedOnceInEventAndOnceInEachZone()
    {
        Guid session = Guid.NewGuid();
        Guid zoneA = Guid.NewGuid();
        Guid zoneB = Guid.NewGuid();

        _counter.Add(_eventId, session, [zoneA]);
        _counter.Add(_eventId, session, [zoneB]);

        EventParticipantCount count = Assert.Single(_counter.TakeCounts());
        Assert.Equal(1, count.ParticipantCount);
        Assert.Equal(2, count.Zones.Count);
        Assert.All(count.Zones, zone => Assert.Equal(1, zone.ParticipantCount));
    }

    [Fact]
    public void TakeCounts_OverlappingZones_CountsParticipantInBoth()
    {
        Guid zoneA = Guid.NewGuid();
        Guid zoneB = Guid.NewGuid();

        _counter.Add(_eventId, Guid.NewGuid(), [zoneA, zoneB]);

        EventParticipantCount count = Assert.Single(_counter.TakeCounts());
        Assert.Equal(new[] { zoneA, zoneB }.Order(), count.Zones.Select(zone => zone.ZoneId).Order());
        Assert.All(count.Zones, zone => Assert.Equal(1, zone.ParticipantCount));
    }

    [Fact]
    public void TakeCounts_TwoEvents_AreCountedSeparately()
    {
        Guid otherEventId = Guid.NewGuid();

        _counter.Add(_eventId, Guid.NewGuid(), []);
        _counter.Add(otherEventId, Guid.NewGuid(), []);
        _counter.Add(otherEventId, Guid.NewGuid(), []);

        Dictionary<Guid, int> counts = _counter.TakeCounts().ToDictionary(c => c.EventId, c => c.ParticipantCount);
        Assert.Equal(1, counts[_eventId]);
        Assert.Equal(2, counts[otherEventId]);
    }

    [Fact]
    public void TakeCounts_CalledTwice_StartsANewEmptyWindow()
    {
        _counter.Add(_eventId, Guid.NewGuid(), []);

        _counter.TakeCounts();

        Assert.Empty(_counter.TakeCounts());
    }
}
