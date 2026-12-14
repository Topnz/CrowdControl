using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence;
using CrowdControl.Infrastructure.Persistence.Database;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfEventRepository"/> against a real PostgreSQL: what the in-memory tests cannot show, such as the
/// unique index on name and start time, the cascades and the time limits in SQL.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class EfEventRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = Start.AddHours(12);

    public Task InitializeAsync() => postgres.ClearAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetAllAsync_NoEvents_IsEmpty()
    {
        Assert.Empty(await Repository(postgres.CreateContext()).GetAllAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetEventAsync_UnknownId_IsNull()
    {
        Assert.Null(await Repository(postgres.CreateContext()).GetEventAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task SaveAsync_EventWithAZone_IsReadBackWithItsIdCornersInOrderAndZone()
    {
        Event saved = NewEvent("Roskilde");
        Zone zone = new(Guid.NewGuid(), "Orange Scene", Square(55.611, 12.081, 0.002), 500);
        saved.AddZone(zone);
        await Repository(postgres.CreateContext()).SaveAsync(saved, CancellationToken.None);

        Event? read = await Repository(postgres.CreateContext()).GetEventAsync(saved.Id);

        Assert.NotNull(read);
        Assert.NotEqual(Guid.Empty, read.Id);
        Assert.Equal(("Roskilde", Start, End, 10), (read.Name, read.StartTime, read.EndTime, read.SendInterval));
        Assert.Equal(saved.Perimeter.GeoPoints.Select(Corner), read.Perimeter.GeoPoints.Select(Corner));
        Zone readZone = Assert.Single(read.Zones);
        Assert.Equal((zone.Id, "Orange Scene", (int?)500), (readZone.Id, readZone.Name, readZone.Capacity));
    }

    [Fact]
    public async Task GetAllAsync_ThreeEvents_GivesAllThree()
    {
        foreach (string name in new[] { "A", "B", "C" })
        {
            await Repository(postgres.CreateContext()).SaveAsync(NewEvent(name), CancellationToken.None);
        }

        IReadOnlyList<Event> all = await Repository(postgres.CreateContext()).GetAllAsync(CancellationToken.None);

        Assert.Equal(["A", "B", "C"], all.Select(e => e.Name).Order());
    }

    // The alternate key of the GR diagram (name + start time) is a unique index in main-db
    [Fact]
    public async Task SaveAsync_SameNameAndStartTime_ThrowsForName()
    {
        await Repository(postgres.CreateContext()).SaveAsync(NewEvent("Roskilde"), CancellationToken.None);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => Repository(postgres.CreateContext()).SaveAsync(NewEvent("Roskilde"), CancellationToken.None));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public async Task UpdateAsync_EventNeverSaved_Throws()
    {
        Event unsaved = NewEvent("Roskilde");
        unsaved.AssignId(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Repository(postgres.CreateContext()).UpdateAsync(unsaved, CancellationToken.None));
    }

    // Removing a zone deletes its history through the foreign key's cascade; the event's history stays
    [Fact]
    public async Task UpdateAsync_ZoneRemoved_DeletesOnlyThatZonesHistory()
    {
        Event saved = NewEvent("Roskilde");
        Zone zone = new(Guid.NewGuid(), "Orange Scene", Square(55.611, 12.081, 0.002));
        saved.AddZone(zone);
        await Repository(postgres.CreateContext()).SaveAsync(saved, CancellationToken.None);
        await SaveHistoryAsync(saved.Id, zone.Id, Start);

        saved.RemoveZone(zone.Id);
        await Repository(postgres.CreateContext()).UpdateAsync(saved, CancellationToken.None);

        await using MainDbContext db = postgres.CreateContext();
        Assert.Empty(db.ZoneHistoryEntries);
        Assert.Single(db.HistoryEntries);
    }

    // The end time is excluded: an event that ends exactly now is no longer active
    [Fact]
    public async Task GetActiveAsync_EventEndingExactlyNow_IsNotActive_ButOneSecondLaterItIs()
    {
        await Repository(postgres.CreateContext()).SaveAsync(NewEvent("Ends now"), CancellationToken.None);

        Assert.Empty(await Repository(postgres.CreateContext()).GetActiveAsync(End, CancellationToken.None));
        Assert.Single(await Repository(postgres.CreateContext()).GetActiveAsync(End.AddSeconds(-1), CancellationToken.None));
    }

    // ID-39: only events that ended before the cut-off are deleted, with their history
    [Fact]
    public async Task DeleteEndedBeforeAsync_DeletesOnlyEventsEndedBeforeTheCutoff_WithTheirHistory()
    {
        Event ended = NewEvent("Ended", end: End.AddSeconds(-1));
        Event endsAtCutoff = NewEvent("Ends at the cut-off");
        await Repository(postgres.CreateContext()).SaveAsync(ended, CancellationToken.None);
        await Repository(postgres.CreateContext()).SaveAsync(endsAtCutoff, CancellationToken.None);
        await SaveHistoryAsync(ended.Id, zoneId: null, Start);

        int deleted = await Repository(postgres.CreateContext()).DeleteEndedBeforeAsync(End, CancellationToken.None);

        Assert.Equal(1, deleted);
        await using MainDbContext db = postgres.CreateContext();
        Assert.Equal(["Ends at the cut-off"], db.Events.Select(e => e.Name));
        Assert.Empty(db.HistoryEntries);
    }

    [Fact]
    public async Task DeleteAsync_ExistingEvent_DeletesItWithItsZonesAndHistory()
    {
        Event saved = NewEvent("Roskilde");
        Zone zone = new(Guid.NewGuid(), "Orange Scene", Square(55.611, 12.081, 0.002));
        saved.AddZone(zone);
        await Repository(postgres.CreateContext()).SaveAsync(saved, CancellationToken.None);
        await SaveHistoryAsync(saved.Id, zone.Id, Start);

        Assert.True(await Repository(postgres.CreateContext()).DeleteAsync(saved.Id, CancellationToken.None));

        await using MainDbContext db = postgres.CreateContext();
        Assert.Empty(db.Events);
        Assert.Empty(db.HistoryEntries);
        Assert.Empty(db.ZoneHistoryEntries);
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ReturnsFalse()
    {
        Assert.False(await Repository(postgres.CreateContext()).DeleteAsync(Guid.NewGuid(), CancellationToken.None));
    }

    private static EfEventRepository Repository(MainDbContext db) => new(db);

    private async Task SaveHistoryAsync(Guid eventId, Guid? zoneId, DateTime timestamp)
    {
        await using MainDbContext db = postgres.CreateContext();
        await new EfHistoryRepository(db).SaveAsync(
            [new HistoryEntry(eventId, timestamp, 10)],
            zoneId is null ? [] : [new ZoneHistoryEntry(zoneId.Value, timestamp, 4)],
            CancellationToken.None);
    }

    private static Event NewEvent(string name, DateTime? end = null) =>
        new(name, Start, end ?? End, 10, Square(55.61, 12.08, 0.02));

    private static (double, double) Corner(GeoPoint point) => (point.Latitude, point.Longitude);

    private static Boundary Square(double south, double west, double size) => new(new List<GeoPoint>
    {
        new() { Latitude = south, Longitude = west },
        new() { Latitude = south, Longitude = west + size },
        new() { Latitude = south + size, Longitude = west + size },
        new() { Latitude = south + size, Longitude = west }
    });
}
