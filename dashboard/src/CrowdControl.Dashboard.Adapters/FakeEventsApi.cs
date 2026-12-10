using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IEventsApi"/> without the Api (?feed=fake): a running demo event, the fake Smukfest
/// (<see cref="FakeSmukfest"/>) with its five stages as zones, which zones can be added to and which
/// can be edited; new events can be created next to it. Events and zones can be deleted (ID-35/36),
/// until the page is reloaded. More events in every state fill the sidebar's
/// lists (ID-24): another running one that ends two minutes after the page was opened (to see it move
/// to Past Events), upcoming ones and ended ones. The names are the Balsamiq mockup's. It answers like the Api, with the same keys and messages:
/// an empty name or fewer than 3 points ("name"/"area", like the DTO's attributes), a zone
/// outside the event ("area") and a taken name ignoring case ("name").
/// "Outside the event" is only checked roughly, against the event's bounding box: the exact rule
/// (corners inside and no crossing edges) lives in processing-server's domain, and the dashboard
/// has no business rules of its own (CLAUDE.md §9.1). The rough check is enough to see the
/// error for "area" on a page without the Api.
/// For the same reason, an area whose edges cross each other (a bow tie) is accepted for both
/// events and zones, although the real Api rejects it with "area" (CLAUDE.md §9.3, decision 10).
/// Try that error against the real Api.
/// </summary>
public class FakeEventsApi : IEventsApi
{
    /// <summary>The demo event's ID, e.g. for a link while developing.</summary>
    public static readonly Guid DemoEventId = new Guid("0193a5c4-7b2e-7c1a-9f00-000000000001");

    /// <summary>Last year's fake Smukfest, an ended event with zones, for the History page.</summary>
    public static readonly Guid PastSmukfestId = new Guid("0193a5c4-7b2e-7c1a-9f00-000000000002");

    private readonly List<EventDto> _events = [];
    private readonly object _lock = new object();

    /// <summary>Creates the fake with the made-up Smukfest and the other demo events.</summary>
    public FakeEventsApi()
    {
        DateTime now = DateTime.UtcNow;
        _events.Add(CreateDemoEvent(now));
        _events.Add(OtherEvent("Friday Bar Week 44", now.AddHours(-3), now.AddMinutes(2)));
        _events.Add(OtherEvent("Study Start 2026", now.AddDays(2), now.AddDays(2).AddHours(8)));
        _events.Add(OtherEvent("Friday Bar Week 46", now.AddDays(9), now.AddDays(9).AddHours(6)));
        _events.Add(OtherEvent("Company Dating Autumn", now.AddDays(30), now.AddDays(30).AddHours(6)));
        _events.Add(OtherEvent("Friday Bar Week 42", now.AddDays(-7), now.AddDays(-7).AddHours(6)));
        _events.Add(PastSmukfest(now));
        _events.Add(OtherEvent("Company Dating Spring", now.AddMonths(-8), now.AddMonths(-8).AddHours(6)));
        _events.Add(OtherEvent("Study Start 2025", now.AddYears(-1), now.AddYears(-1).AddHours(8)));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<EventDto> copies = _events.Select(Copy).ToList();
            return Task.FromResult(copies);
        }
    }

    /// <inheritdoc />
    public Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            // "required" does not stop a page from passing null, so it is treated as no points
            List<GeoPointDto> area = request.Area ?? [];

            // Like the DTO's attributes in the Api (normalized keys, as HttpEventsApi gives them)
            Dictionary<string, string[]> errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                errors["name"] = ["The Name field is required."];
            }
            if (request.SendIntervalSeconds < 1)
            {
                errors["sendIntervalSeconds"] = ["The field SendIntervalSeconds must be between 1 and 2147483647."];
            }
            if (area.Count < 3)
            {
                errors["area"] = ["The field Area must be a string or array type with a minimum length of '3'."];
            }
            if (errors.Count > 0)
            {
                throw new ApiValidationException(errors);
            }

            // Like EventService.CreateAsync (end in the future), the domain (end after start) and
            // the repository (name and start time unique)
            if (request.EndTime <= DateTimeOffset.UtcNow)
            {
                throw new ApiValidationException(new Dictionary<string, string[]> { ["endTime"] = ["End time must be in the future"] });
            }
            if (request.EndTime <= request.StartTime)
            {
                throw new ApiValidationException(new Dictionary<string, string[]> { ["endTime"] = ["End time must be after start time"] });
            }
            if (_events.Any(stored => stored.Name == request.Name && stored.StartTime == request.StartTime.UtcDateTime))
            {
                throw new ApiValidationException(new Dictionary<string, string[]> { ["name"] = ["An event with the same name and start time already exists"] });
            }

            EventDto createdEvent = new EventDto
            {
                EventId = Guid.CreateVersion7(),
                Name = request.Name,
                StartTime = request.StartTime.UtcDateTime,
                EndTime = request.EndTime.UtcDateTime,
                SendIntervalSeconds = request.SendIntervalSeconds,
                Area = area.Select(CopyPoint).ToList(),
                Zones = []
            };
            _events.Add(createdEvent);

            return Task.FromResult(Copy(createdEvent));
        }
    }

    /// <inheritdoc />
    public Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(Copy(Find(eventId)));
        }
    }

    /// <inheritdoc />
    public Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            EventDto existingEvent = Find(eventId);
            // "required" does not stop a page from passing null, so it is treated as no points
            List<GeoPointDto> area = request.Area ?? [];

            // Like the DTO's attributes in the Api: both fields are checked before the domain
            Dictionary<string, string[]> errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                errors["name"] = ["The Name field is required."];
            }
            if (area.Count < 3)
            {
                errors["area"] = ["The zone must have at least 3 points."];
            }
            if (request.Capacity < 1)
            {
                errors["capacity"] = ["The field Capacity must be between 1 and 2147483647."];
            }
            if (errors.Count > 0)
            {
                throw new ApiValidationException(errors);
            }

            // Like Event.AddZone in the domain: first the area, then the name
            if (!area.All(point => IsInsideBoundingBox(existingEvent.Area, point)))
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["area"] = ["The zone must lie inside the event's area"]
                });
            }
            if (existingEvent.Zones.Any(zone => string.Equals(zone.Name, request.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["name"] = [$"The event already has a zone named \"{request.Name}\""]
                });
            }

            ZoneDto zone = new ZoneDto
            {
                ZoneId = Guid.CreateVersion7(),
                Name = request.Name,
                Area = area.Select(CopyPoint).ToList(),
                Capacity = request.Capacity
            };
            existingEvent.Zones.Add(zone);

            return Task.FromResult(Copy(zone));
        }
    }

    /// <inheritdoc />
    public Task<ZoneDto> EditZoneAsync(Guid eventId, Guid zoneId, EditZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            EventDto existingEvent = Find(eventId);
            int index = existingEvent.Zones.FindIndex(zone => zone.ZoneId == zoneId);
            if (index < 0)
            {
                throw new ZoneNotFoundException(eventId, zoneId);
            }
            // "required" does not stop a page from passing null, so it is treated as no points
            List<GeoPointDto> area = request.Area ?? [];

            // Like the DTO's attributes in the Api: both fields are checked before the domain
            Dictionary<string, string[]> errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                errors["name"] = ["The Name field is required."];
            }
            if (area.Count < 3)
            {
                errors["area"] = ["The zone must have at least 3 points."];
            }
            if (request.Capacity < 1)
            {
                errors["capacity"] = ["The field Capacity must be between 1 and 2147483647."];
            }
            if (errors.Count > 0)
            {
                throw new ApiValidationException(errors);
            }

            if (!area.All(point => IsInsideBoundingBox(existingEvent.Area, point)))
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["area"] = ["The zone must lie inside the event's area"]
                });
            }

            // Like Event.EditZone: the zone may keep its own name
            if (existingEvent.Zones.Any(other => other.ZoneId != zoneId
                                                 && string.Equals(other.Name, request.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["name"] = [$"The event already has a zone named \"{request.Name}\""]
                });
            }

            ZoneDto zone = new ZoneDto
            {
                ZoneId = zoneId,
                Name = request.Name,
                Area = area.Select(CopyPoint).ToList(),
                Capacity = request.Capacity
            };
            existingEvent.Zones[index] = zone;

            return Task.FromResult(Copy(zone));
        }
    }

    /// <inheritdoc />
    public Task<EventDto> EditEventAsync(Guid eventId, EditEventRequestDto request, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            EventDto existingEvent = Find(eventId);
            // "required" does not stop a page from passing null, so it is treated as no points
            List<GeoPointDto> area = request.Area ?? [];

            // Like the DTO's attributes in the Api (normalized keys, as HttpEventsApi gives them)
            Dictionary<string, string[]> errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                errors["name"] = ["The Name field is required."];
            }
            if (request.SendIntervalSeconds < 1)
            {
                errors["sendIntervalSeconds"] = ["The field SendIntervalSeconds must be between 1 and 2147483647."];
            }
            if (area.Count < 3)
            {
                errors["area"] = ["The field Area must be a string or array type with a minimum length of '3'."];
            }
            if (errors.Count > 0)
            {
                throw new ApiValidationException(errors);
            }

            // Like EventService.EditAsync (the end must be in the future), then Event.Update in the
            // domain; the rough bounding-box check stands in for "the new area must not leave a zone outside"
            if (request.EndTime <= DateTimeOffset.UtcNow)
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["endTime"] = ["End time must be in the future"]
                });
            }
            if (request.EndTime <= request.StartTime)
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["endTime"] = ["End time must be after start time"]
                });
            }
            if (existingEvent.Zones.Any(zone => !zone.Area.All(point => IsInsideBoundingBox(area, point))))
            {
                throw new ApiValidationException(new Dictionary<string, string[]>
                {
                    ["area"] = ["The new area must contain all of the event's zones"]
                });
            }

            // EventDto is init-only, so the stored event is replaced; the zones are kept
            EventDto editedEvent = new EventDto
            {
                EventId = existingEvent.EventId,
                Name = request.Name,
                StartTime = request.StartTime.UtcDateTime,
                EndTime = request.EndTime.UtcDateTime,
                SendIntervalSeconds = request.SendIntervalSeconds,
                Area = area.Select(CopyPoint).ToList(),
                Zones = existingEvent.Zones
            };
            _events[_events.IndexOf(existingEvent)] = editedEvent;

            return Task.FromResult(Copy(editedEvent));
        }
    }

    /// <inheritdoc />
    public Task DeleteEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            // Like EventService.DeleteAsync: any event, also an ended one
            _events.Remove(Find(eventId));
            return Task.CompletedTask;
        }
    }

    /// <inheritdoc />
    public Task DeleteZoneAsync(Guid eventId, Guid zoneId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            // Like Event.RemoveZone: only the event's own zones are found
            EventDto existingEvent = Find(eventId);
            int removed = existingEvent.Zones.RemoveAll(zone => zone.ZoneId == zoneId);
            if (removed == 0)
            {
                throw new ZoneNotFoundException(eventId, zoneId);
            }
            return Task.CompletedTask;
        }
    }

    private EventDto Find(Guid eventId)
    {
        return _events.FirstOrDefault(storedEvent => storedEvent.EventId == eventId)
               ?? throw new EventNotFoundException(eventId);
    }

    private static bool IsInsideBoundingBox(List<GeoPointDto> area, GeoPointDto point)
    {
        return point.Latitude >= area.Min(corner => corner.Latitude)
            && point.Latitude <= area.Max(corner => corner.Latitude)
            && point.Longitude >= area.Min(corner => corner.Longitude)
            && point.Longitude <= area.Max(corner => corner.Longitude);
    }

    // The fake Smukfest, where FakeHeatmapFeed sends its crowd, so the heatmap, the zones and their
    // counts lie on top of each other on the map. Running: it started yesterday and lasts four days.
    private static EventDto CreateDemoEvent(DateTime now)
    {
        return new EventDto
        {
            EventId = DemoEventId,
            Name = FakeSmukfest.Name,
            StartTime = now.AddDays(-1),
            EndTime = now.AddDays(3),
            SendIntervalSeconds = 30,
            Area = FakeSmukfest.Area(),
            Zones = FakeSmukfest.Zones()
        };
    }

    // Last year's fake Smukfest: the same site and stages, four days that ended four months ago
    private static EventDto PastSmukfest(DateTime now)
    {
        DateTime start = now.Date.AddDays(-124).AddHours(12);
        return new EventDto
        {
            EventId = PastSmukfestId,
            Name = "Smukfest 2025 (fake)",
            StartTime = start,
            EndTime = start.AddDays(4),
            SendIntervalSeconds = 30,
            Area = FakeSmukfest.Area(),
            Zones = FakeSmukfest.Zones()
        };
    }

    // The other events share the demo event's area and have no zones
    private static EventDto OtherEvent(string name, DateTime start, DateTime end)
    {
        return new EventDto
        {
            EventId = Guid.CreateVersion7(),
            Name = name,
            StartTime = start,
            EndTime = end,
            SendIntervalSeconds = 30,
            Area = Rectangle(55.6741, 55.6781, 12.5653, 12.5723),
            Zones = []
        };
    }

    private static List<GeoPointDto> Rectangle(double south, double north, double west, double east)
    {
        return FakeSmukfest.Rectangle(south, north, west, east);
    }

    // Copies are returned, so a page cannot change the fake's data by changing a DTO
    private static EventDto Copy(EventDto source)
    {
        return new EventDto
        {
            EventId = source.EventId,
            Name = source.Name,
            StartTime = source.StartTime,
            EndTime = source.EndTime,
            SendIntervalSeconds = source.SendIntervalSeconds,
            Area = source.Area.Select(CopyPoint).ToList(),
            Zones = source.Zones.Select(zone => Copy(zone)).ToList()
        };
    }

    private static ZoneDto Copy(ZoneDto source)
    {
        return new ZoneDto
        {
            ZoneId = source.ZoneId,
            Name = source.Name,
            Area = source.Area.Select(CopyPoint).ToList(),
            Capacity = source.Capacity
        };
    }

    private static GeoPointDto CopyPoint(GeoPointDto point)
    {
        return new GeoPointDto { Latitude = point.Latitude, Longitude = point.Longitude };
    }
}
