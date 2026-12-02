using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IEventsApi"/> without the Api (?feed=fake): a running demo event, which zones can be
/// added to, and more events in every state for the sidebar's lists (ID-24): another running one
/// that ends two minutes after the page was opened (to see it move to Past Events), upcoming ones
/// and ended ones. The names are the Balsamiq mockup's. It answers like the Api, with the same keys and messages:
/// an empty name or fewer than 3 points ("name"/"area", like the DTO's attributes), a zone
/// outside the event ("area") and a taken name ignoring case ("name").
/// "Outside the event" is only checked roughly, against the event's bounding box: the exact rule
/// (corners inside and no crossing edges) lives in processing-server's domain, and the dashboard
/// has no business rules of its own (CLAUDE.md §9.1). The rough check is enough to see the
/// error for "area" on a page without the Api.
/// </summary>
public class FakeEventsApi : IEventsApi
{
    /// <summary>The demo event's ID, e.g. for a link while developing.</summary>
    public static readonly Guid DemoEventId = new Guid("0193a5c4-7b2e-7c1a-9f00-000000000001");

    private readonly List<EventDto> _events = [];
    private readonly object _lock = new object();

    public FakeEventsApi()
    {
        DateTime now = DateTime.UtcNow;
        _events.Add(CreateDemoEvent(now));
        _events.Add(OtherEvent("Friday Bar Week 44", now.AddHours(-3), now.AddMinutes(2)));
        _events.Add(OtherEvent("Study Start 2026", now.AddDays(2), now.AddDays(2).AddHours(8)));
        _events.Add(OtherEvent("Friday Bar Week 46", now.AddDays(9), now.AddDays(9).AddHours(6)));
        _events.Add(OtherEvent("Company Dating Autumn", now.AddDays(30), now.AddDays(30).AddHours(6)));
        _events.Add(OtherEvent("Friday Bar Week 42", now.AddDays(-7), now.AddDays(-7).AddHours(6)));
        _events.Add(OtherEvent("Company Dating Spring", now.AddMonths(-8), now.AddMonths(-8).AddHours(6)));
        _events.Add(OtherEvent("Study Start 2025", now.AddYears(-1), now.AddYears(-1).AddHours(8)));
    }

    public Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<EventDto> copies = _events.Select(Copy).ToList();
            return Task.FromResult(copies);
        }
    }

    public Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(Copy(Find(eventId)));
        }
    }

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
                Area = area.Select(CopyPoint).ToList()
            };
            existingEvent.Zones.Add(zone);

            return Task.FromResult(Copy(zone));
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

    // The same area as FakeHeatmapFeed's grid (20 × 20 cells from 55.6741, 12.5653), so the
    // fake heatmap and the fake event lie on top of each other on the map
    private static EventDto CreateDemoEvent(DateTime now)
    {
        return new EventDto
        {
            EventId = DemoEventId,
            Name = "Demo-event (fake)",
            StartTime = now.AddHours(-1),
            EndTime = now.AddHours(11),
            SendIntervalSeconds = 10,
            Area = Rectangle(55.6741, 55.6781, 12.5653, 12.5723),
            Zones =
            [
                new ZoneDto { ZoneId = Guid.CreateVersion7(), Name = "Scene", Area = Rectangle(55.6745, 55.6760, 12.5660, 12.5690) }
            ]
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
        return
        [
            new GeoPointDto { Latitude = south, Longitude = west },
            new GeoPointDto { Latitude = north, Longitude = west },
            new GeoPointDto { Latitude = north, Longitude = east },
            new GeoPointDto { Latitude = south, Longitude = east }
        ];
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
        return new ZoneDto { ZoneId = source.ZoneId, Name = source.Name, Area = source.Area.Select(CopyPoint).ToList() };
    }

    private static GeoPointDto CopyPoint(GeoPointDto point)
    {
        return new GeoPointDto { Latitude = point.Latitude, Longitude = point.Longitude };
    }
}
