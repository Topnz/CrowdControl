package dk.crowdcontrol.ingestion.adapter.rabbit.in;

import dk.crowdcontrol.ingestion.adapter.rabbit.in.dto.EventMessage;
import dk.crowdcontrol.ingestion.adapter.rabbit.in.dto.GeoPointMessage;
import dk.crowdcontrol.ingestion.adapter.rabbit.in.dto.ZoneMessage;
import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import dk.crowdcontrol.ingestion.domain.Zone;

import java.time.Duration;
import java.util.List;
import java.util.Objects;

/** Translates EventCreated/EventUpdated messages into the domain's Event, Zone and Boundary. */
final class EventMessageMapper
{
  private EventMessageMapper()
  {
  }

  /**
   * @param message the event as received from processing-server
   * @return the event in the domain
   * @throws IllegalArgumentException if the domain rejects the data, e.g. end before start
   * @throws NullPointerException     if a required field is missing
   */
  static Event toDomain(EventMessage message)
  {
    List<Zone> zones = Objects.requireNonNull(message.zones(), "zones").stream()
        .map(EventMessageMapper::toDomain)
        .toList();
    return new Event(
        message.eventId(),
        message.name(),
        Objects.requireNonNull(message.startTime(), "startTime"),
        Objects.requireNonNull(message.endTime(), "endTime"),
        Duration.ofSeconds(Objects.requireNonNull(message.sendIntervalSeconds(), "sendIntervalSeconds")),
        toBoundary(message.area()),
        zones);
  }

  private static Zone toDomain(ZoneMessage message)
  {
    return new Zone(message.zoneId(), message.name(), toBoundary(message.area()));
  }

  private static Boundary toBoundary(List<GeoPointMessage> points)
  {
    return new Boundary(Objects.requireNonNull(points, "area").stream()
        .map(point -> new GeoPoint(
            Objects.requireNonNull(point.latitude(), "latitude"),
            Objects.requireNonNull(point.longitude(), "longitude")))
        .toList());
  }
}
