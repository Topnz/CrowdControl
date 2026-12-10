using System.Text.Json;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Messaging;

/// <summary>
/// The bodies of the messages on the event-changes exchange (C# -> Java). EventCreated and
/// EventUpdated carry the whole event with its zones, as Event in
/// contracts/schemas/shared/common.v1.json; capacity is not sent, since only processing-server uses
/// it. EventDeleted carries only the event's ID (EventDeleted.v1.json, ID-35). Checked by
/// EventChangeMessageContractTests.
/// </summary>
public static class EventChangeMessage
{
    /// <summary>Routing key of EventCreated (contracts/asyncapi/messaging.yaml).</summary>
    public const string CreatedRoutingKey = "event.created";

    /// <summary>Routing key of EventUpdated (contracts/asyncapi/messaging.yaml).</summary>
    public const string UpdatedRoutingKey = "event.updated";

    /// <summary>Routing key of EventDeleted (contracts/asyncapi/messaging.yaml).</summary>
    public const string DeletedRoutingKey = "event.deleted";

    // Web defaults: camelCase, which Jackson in ingestion-server reads
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The body of EventDeleted.</summary>
    public sealed record EventDeletedMessage(Guid EventId);

    /// <summary>A point in an event-change message.</summary>
    public sealed record GeoPointMessage(double Latitude, double Longitude);

    /// <summary>A zone in an event-change message.</summary>
    public sealed record ZoneMessage(Guid ZoneId, string Name, IReadOnlyList<GeoPointMessage> Area);

    /// <summary>
    /// The body of EventCreated and EventUpdated: the whole event with its area and zones.
    /// </summary>
    public sealed record EventMessage(
        Guid EventId,
        string Name,
        DateTime StartTime,
        DateTime EndTime,
        int SendIntervalSeconds,
        IReadOnlyList<GeoPointMessage> Area,
        IReadOnlyList<ZoneMessage> Zones);

    /// <summary>The event as the message the contract describes.</summary>
    public static EventMessage From(Event source)
    {
        return new EventMessage(
            source.Id,
            source.Name,
            AsUtc(source.StartTime),
            AsUtc(source.EndTime),
            source.SendInterval,
            ToMessage(source.Perimeter),
            source.Zones
                .Select(zone => new ZoneMessage(zone.Id, zone.Name, ToMessage(zone.Boundary)))
                .ToList());
    }

    /// <summary>The event as UTF-8 JSON, ready to publish.</summary>
    public static byte[] Serialize(Event source)
    {
        return JsonSerializer.SerializeToUtf8Bytes(From(source), Json);
    }

    /// <summary>EventDeleted for the event as UTF-8 JSON, ready to publish.</summary>
    public static byte[] SerializeDeleted(Guid eventId)
    {
        return JsonSerializer.SerializeToUtf8Bytes(new EventDeletedMessage(eventId), Json);
    }

    private static List<GeoPointMessage> ToMessage(Boundary boundary)
    {
        return boundary.GeoPoints
            .Select(point => new GeoPointMessage(point.Latitude, point.Longitude))
            .ToList();
    }

    // Times are stored in UTC, but EF Core may read them back as Unspecified; without Kind = Utc
    // the JSON would have no "Z", and Java's Instant could not read it
    private static DateTime AsUtc(DateTime time)
    {
        return time.Kind switch
        {
            DateTimeKind.Utc => time,
            DateTimeKind.Local => time.ToUniversalTime(),
            _ => DateTime.SpecifyKind(time, DateTimeKind.Utc)
        };
    }
}
