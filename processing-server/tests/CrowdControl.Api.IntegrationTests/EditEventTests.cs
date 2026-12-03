using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Messaging;
using CrowdControl.Infrastructure.Persistence.InMemory;
using Microsoft.Extensions.Logging.Abstractions;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// EventService together with the real InMemoryEventRepository, which the Api uses with
/// Persistence:Mode = InMemory. Editing a saved event used to fail here: SaveAsync assigned a
/// new ID to an event that already had one and threw, so PUT /events/{id} returned 500.
/// </summary>
public class EditEventTests
{
    private readonly InMemoryEventRepository _repository = new InMemoryEventRepository();
    private readonly EventService _service;

    public EditEventTests()
    {
        _service = new EventService(_repository,
            new LoggingEventChangePublisher(NullLogger<LoggingEventChangePublisher>.Instance),
            new LiveEventMonitor());
    }

    [Fact]
    public async Task EditAsync_SavedEvent_IsUpdatedInTheRepositoryWithSameIdAndZones()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        created.AddZone(new Zone(Guid.NewGuid(), "Orange Scene", new Boundary(Triangle())));

        await _service.EditAsync(created.Id, "Roskilde 2026", start, start.AddHours(24), 30, Triangle(), CancellationToken.None);

        Event? stored = await _repository.GetEventAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("Roskilde 2026", stored.Name);
        Assert.Equal(30, stored.SendInterval);
        Assert.Equal("Orange Scene", Assert.Single(stored.Zones).Name);
        Assert.Single(await _repository.GetActiveAsync(DateTime.UtcNow, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_EventNeverSaved_Throws()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event neverSaved = new Event("Roskilde", start, start.AddHours(12), 10, new Boundary(Triangle()));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _repository.UpdateAsync(neverSaved, CancellationToken.None));
    }

    private static List<GeoPoint> Triangle()
    {
        return new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.860, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.865, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.865, Longitude = 9.858 }
        };
    }
}
