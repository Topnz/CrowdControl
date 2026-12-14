namespace CrowdControl.Domain.Tests;

/// <summary>
/// HistoryEntry and ZoneHistoryEntry (§1.4): a participant count at a moment for an event or a zone.
/// A count of 0 is a real value (nobody there), a negative count is not.
/// </summary>
public class HistoryEntryTests
{
    private static readonly DateTime Moment = new(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(250_000)]
    public void HistoryEntry_CountOfZeroOrMore_KeepsTheValues(int count)
    {
        Guid eventId = Guid.NewGuid();

        HistoryEntry entry = new(eventId, Moment, count);

        Assert.Equal((eventId, Moment, count), (entry.EventId, entry.Timestamp, entry.ParticipantCount));
    }

    [Fact]
    public void HistoryEntry_NegativeCount_Throws()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new HistoryEntry(Guid.NewGuid(), Moment, -1));

        Assert.Equal("participantCount", exception.ParamName);
    }

    [Fact]
    public void HistoryEntry_EmptyEventId_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => new HistoryEntry(Guid.Empty, Moment, 1));

        Assert.Equal("eventId", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(250_000)]
    public void ZoneHistoryEntry_CountOfZeroOrMore_KeepsTheValues(int count)
    {
        Guid zoneId = Guid.NewGuid();

        ZoneHistoryEntry entry = new(zoneId, Moment, count);

        Assert.Equal((zoneId, Moment, count), (entry.ZoneId, entry.Timestamp, entry.ParticipantCount));
    }

    [Fact]
    public void ZoneHistoryEntry_NegativeCount_Throws()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new ZoneHistoryEntry(Guid.NewGuid(), Moment, -1));

        Assert.Equal("participantCount", exception.ParamName);
    }

    [Fact]
    public void ZoneHistoryEntry_EmptyZoneId_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => new ZoneHistoryEntry(Guid.Empty, Moment, 1));

        Assert.Equal("zoneId", exception.ParamName);
    }
}
