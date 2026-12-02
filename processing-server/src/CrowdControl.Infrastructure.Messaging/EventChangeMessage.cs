using System.Text.Json;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Messaging;

/// <summary>
/// The body of EventCreated and EventUpdated on the event-changes exchange (C# -> Java): the whole
/// event with its zones, as Event in contracts/schemas/shared/common.v1.json. Capacity is not sent,
/// since only processing-server uses it. Checked by EventChangeMessageContractTests.
/// </summary>
public static class EventChangeMessage
{
    /// <summary>Routing key of EventCreated (contracts/asyncapi/messaging.yaml).</summary>
    public const string CreatedRoutingKey = "event.created";

    /// <summary>Routing key of EventUpdated (contracts/asyncapi/messaging.yaml).</summary>
    public const string UpdatedRoutingKey = "event.updated";

    // Web defaults: camelCase, which Jackson in ingestion-server reads
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public sealed record GeoPointMessage(double Latitude, double Longitude);

    public sealed record ZoneMessage(Guid ZoneId, string Name, IReadOnlyList<GeoPointMessage> Area);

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
