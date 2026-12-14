using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence;
using CrowdControl.Infrastructure.Persistence.Database;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfHistoryRepository"/> against a real PostgreSQL (ID-37, ID-38, ID-39): ranges with <c>from</c>
/// included and <c>to</c> excluded, peaks, the key event + timestamp, and deletion after 24 months.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class EfHistoryRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);

    private Guid _eventId;
    private Guid _zoneId;

    public async Task InitializeAsync()
    {
        await postgres.ClearAsync();
        Event saved = new("Roskilde", Start, Start.AddHours(12), 10, Square(55.61, 12.08, 0.02));
        _zoneId = Guid.NewGuid();
        saved.AddZone(new Zone(_zoneId, "Orange Scene", Square(55.611, 12.081, 0.002)));
        await using MainDbContext db = postgres.CreateContext();
        await new EfEventRepository(db).SaveAsync(saved, CancellationToken.None);
        _eventId = saved.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task NothingStored_GivesNoEntriesAndNoPeaks()
    {
        EfHistoryRepository history = Repository();

        Assert.Empty(await history.GetEventEntriesAsync(_eventId, Start, Start.AddHours(1), CancellationToken.None));
        Assert.Empty(await history.GetZoneEntriesAsync([_zoneId], Start, Start.AddHours(1), CancellationToken.None));
        Assert.Null(await history.GetEventPeakAsync(_eventId, Start, Start.AddHours(1), CancellationToken.None));
        Assert.Null(await history.GetZonePeakAsync(_zoneId, Start, Start.AddHours(1), CancellationToken.None));
        Assert.False(await history.ExistsAsync(_eventId, Start, CancellationToken.None));
    }

    [Fact]
    public async Task OneMoment_IsStoredAndFound()
    {
        await SaveAsync(Start, eventCount: 12, zoneCount: 5);

        EfHistoryRepository history = Repository();
        Assert.True(await history.ExistsAsync(_eventId, Start, CancellationToken.None));
        HistoryEntry entry = Assert.Single(await history.GetEventEntriesAsync(_eventId, Start, Start.AddSeconds(1), CancellationToken.None));
        Assert.Equal(12, entry.ParticipantCount);
        ZoneHistoryEntry zoneEntry = Assert.Single(await history.GetZoneEntriesAsync([_zoneId], Start, Start.AddSeconds(1), CancellationToken.None));
        Assert.Equal(5, zoneEntry.ParticipantCount);
    }

    // from is included and to is not, so two ranges that meet never both hold a moment
    [Fact]
    public async Task GetEntries_ManyMoments_GivesThoseFromIncludedToExcludedOldestFirst()
    {
        for (int i = 0; i < 5; i++)
        {
            await SaveAsync(Start.AddSeconds(10 * i), eventCount: i, zoneCount: i);
        }

        EfHistoryRepository history = Repository();
        IReadOnlyList<HistoryEntry> entries = await history.GetEventEntriesAsync(
            _eventId, Start.AddSeconds(10), Start.AddSeconds(40), CancellationToken.None);
        IReadOnlyList<ZoneHistoryEntry> zoneEntries = await history.GetZoneEntriesAsync(
            [_zoneId], Start.AddSeconds(10), Start.AddSeconds(40), CancellationToken.None);

        Assert.Equal([1, 2, 3], entries.Select(e => e.ParticipantCount));
        Assert.Equal([1, 2, 3], zoneEntries.Select(e => e.ParticipantCount));
    }

    [Fact]
    public async Task GetZoneEntries_NoZoneIds_IsEmpty()
    {
        await SaveAsync(Start, eventCount: 12, zoneCount: 5);

        Assert.Empty(await Repository().GetZoneEntriesAsync([], Start, Start.AddHours(1), CancellationToken.None));
    }

    // When the highest count was reached more than once, the peak is the first time (ID-38)
    [Fact]
    public async Task GetPeak_HighestCountReachedTwice_IsTheFirstTime()
    {
        await SaveAsync(Start, eventCount: 5, zoneCount: 2);
        await SaveAsync(Start.AddSeconds(10), eventCount: 9, zoneCount: 7);
        await SaveAsync(Start.AddSeconds(20), eventCount: 9, zoneCount: 7);

        EfHistoryRepository history = Repository();
        HistoryEntry? peak = await history.GetEventPeakAsync(_eventId, Start, Start.AddHours(1), CancellationToken.None);
        ZoneHistoryEntry? zonePeak = await history.GetZonePeakAsync(_zoneId, Start, Start.AddHours(1), CancellationToken.None);

        Assert.Equal((9, Start.AddSeconds(10)), (peak!.ParticipantCount, peak.Timestamp));
        Assert.Equal((7, Start.AddSeconds(10)), (zonePeak!.ParticipantCount, zonePeak.Timestamp));
    }

    // The key is the event + timestamp (§1.4), so one moment can only be stored once
    [Fact]
    public async Task SaveAsync_SameMomentTwice_IsRejectedByTheKey()
    {
        await SaveAsync(Start, eventCount: 5, zoneCount: 2);

        await Assert.ThrowsAnyAsync<Exception>(() => SaveAsync(Start, eventCount: 6, zoneCount: 3));
    }

    // ID-39: entries exactly at the cut-off are kept; only older ones are deleted
    [Fact]
    public async Task DeleteOlderThanAsync_KeepsEntriesExactlyAtTheCutoff()
    {
        await SaveAsync(Start, eventCount: 5, zoneCount: 2);
        await SaveAsync(Start.AddSeconds(10), eventCount: 6, zoneCount: 3);

        int deleted = await Repository().DeleteOlderThanAsync(Start.AddSeconds(10), CancellationToken.None);

        Assert.Equal(2, deleted);
        await using MainDbContext db = postgres.CreateContext();
        Assert.Equal([Start.AddSeconds(10)], db.HistoryEntries.Select(e => e.Timestamp));
        Assert.Equal([Start.AddSeconds(10)], db.ZoneHistoryEntries.Select(e => e.Timestamp));
    }

    private async Task SaveAsync(DateTime timestamp, int eventCount, int zoneCount)
    {
        await using MainDbContext db = postgres.CreateContext();
        await new EfHistoryRepository(db).SaveAsync(
            [new HistoryEntry(_eventId, timestamp, eventCount)],
            [new ZoneHistoryEntry(_zoneId, timestamp, zoneCount)],
            CancellationToken.None);
    }

    /// <summary>A repository with a fresh context, so every query reads from the database.</summary>
    private EfHistoryRepository Repository() => new(postgres.CreateContext());

    private static Boundary Square(double south, double west, double size) => new(new List<GeoPoint>
    {
        new() { Latitude = south, Longitude = west },
        new() { Latitude = south, Longitude = west + size },
        new() { Latitude = south + size, Longitude = west + size },
        new() { Latitude = south + size, Longitude = west }
    });
}
