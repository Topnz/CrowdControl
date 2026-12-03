package dk.crowdcontrol.ingestion.adapter.persistence;

import dk.crowdcontrol.ingestion.adapter.persistence.EventRows.CornerRow;
import dk.crowdcontrol.ingestion.adapter.persistence.EventRows.EventRow;
import dk.crowdcontrol.ingestion.adapter.persistence.EventRows.ZoneRow;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import dk.crowdcontrol.ingestion.domain.Zone;
import org.springframework.context.annotation.Profile;
import org.springframework.jdbc.core.simple.JdbcClient;
import org.springframework.stereotype.Repository;
import org.springframework.transaction.annotation.Transactional;

import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;
import java.util.stream.Collectors;

/**
 * Stores the active events in event-db (PostgreSQL, tables from V1__create_active_events.sql).
 * Used in every profile except "offline", which uses InMemoryActiveEventRepository.
 * <p>
 * An event is always written as a whole: createOrReplace replaces its area and zones, which
 * fits EventCreated/EventUpdated (ID-23), since both carry the whole event. Deleting an event
 * deletes its corners and zones through ON DELETE CASCADE.
 */
@Repository
@Profile("!offline")
public class JdbcActiveEventRepository implements ActiveEventRepository
{
  private final JdbcClient jdbc;

  /** @param jdbc the connection to event-db */
  public JdbcActiveEventRepository(JdbcClient jdbc)
  {
    this.jdbc = jdbc;
  }

  @Override
  @Transactional(readOnly = true)
  public Optional<Event> findById(UUID eventId)
  {
    Optional<EventRow> row = jdbc.sql("""
            SELECT id, name, start_time, end_time, send_interval_seconds
            FROM events WHERE id = :id""")
        .param("id", eventId)
        .query(EventRows::eventRow)
        .optional();
    if (row.isEmpty())
      return Optional.empty();

    List<CornerRow> perimeter = jdbc.sql("""
            SELECT event_id AS owner_id, latitude, longitude
            FROM event_perimeters WHERE event_id = :id ORDER BY corner_no""")
        .param("id", eventId)
        .query(EventRows::cornerRow)
        .list();

    return Optional.of(toEvent(row.get(), perimeter, findZones(eventId)));
  }

  @Override
  public Set<UUID> findAllIds()
  {
    return Set.copyOf(jdbc.sql("SELECT id FROM events").query(UUID.class).list());
  }

  @Override
  @Transactional
  public void createOrReplace(Event event)
  {
    jdbc.sql("""
            INSERT INTO events (id, name, start_time, end_time, send_interval_seconds)
            VALUES (:id, :name, :start, :end, :interval)
            ON CONFLICT (id) DO UPDATE SET
                name = EXCLUDED.name,
                start_time = EXCLUDED.start_time,
                end_time = EXCLUDED.end_time,
                send_interval_seconds = EXCLUDED.send_interval_seconds""")
        .param("id", event.getId())
        .param("name", event.getName())
        .param("start", EventRows.toDb(event.getStartTime()))
        .param("end", EventRows.toDb(event.getEndTime()))
        .param("interval", event.getSendInterval().toSeconds())
        .update();

    jdbc.sql("DELETE FROM event_perimeters WHERE event_id = :id").param("id", event.getId()).update();
    insertCorners("event_perimeters", "event_id", event.getId(), event.getPerimeter().getGeoPoints());

    // Removing the zones also removes their corners (ON DELETE CASCADE)
    jdbc.sql("DELETE FROM zones WHERE event_id = :id").param("id", event.getId()).update();
    for (Zone zone : event.getZones())
    {
      jdbc.sql("INSERT INTO zones (id, event_id, name) VALUES (:id, :eventId, :name)")
          .param("id", zone.getId())
          .param("eventId", event.getId())
          .param("name", zone.getName())
          .update();
      insertCorners("zone_boundaries", "zone_id", zone.getId(), zone.getBoundary().getGeoPoints());
    }
  }

  @Override
  public void delete(UUID eventId)
  {
    jdbc.sql("DELETE FROM events WHERE id = :id").param("id", eventId).update();
  }

  @Override
  public int deleteEndedBefore(Instant time)
  {
    return jdbc.sql("DELETE FROM events WHERE end_time < :time")
        .param("time", EventRows.toDb(time))
        .update();
  }

  /** @return the event's zones with their corners, in a stable order (by zone ID) */
  private List<Zone> findZones(UUID eventId)
  {
    List<ZoneRow> zones = jdbc.sql("SELECT id, name FROM zones WHERE event_id = :id ORDER BY id")
        .param("id", eventId)
        .query(EventRows::zoneRow)
        .list();
    if (zones.isEmpty())
      return List.of();

    Map<UUID, List<CornerRow>> cornersByZone = jdbc.sql("""
            SELECT b.zone_id AS owner_id, b.latitude, b.longitude
            FROM zone_boundaries b JOIN zones z ON z.id = b.zone_id
            WHERE z.event_id = :id
            ORDER BY b.zone_id, b.corner_no""")
        .param("id", eventId)
        .query(EventRows::cornerRow)
        .list()
        .stream()
        .collect(Collectors.groupingBy(CornerRow::ownerId));

    return zones.stream()
        .map(zone -> new Zone(zone.id(), zone.name(),
            EventRows.toBoundary(cornersByZone.getOrDefault(zone.id(), List.of()))))
        .toList();
  }

  /** Inserts the corners numbered from 0 in the order the area was drawn. */
  private void insertCorners(String table, String ownerColumn, UUID ownerId, List<GeoPoint> corners)
  {
    String sql = "INSERT INTO " + table + " (" + ownerColumn + ", corner_no, latitude, longitude)"
        + " VALUES (:owner, :no, :lat, :lon)";
    for (int i = 0; i < corners.size(); i++)
    {
      jdbc.sql(sql)
          .param("owner", ownerId)
          .param("no", i)
          .param("lat", corners.get(i).getLatitude())
          .param("lon", corners.get(i).getLongitude())
          .update();
    }
  }

  private static Event toEvent(EventRow row, List<CornerRow> perimeter, List<Zone> zones)
  {
    return new Event(row.id(), row.name(), row.startTime(), row.endTime(),
        Duration.ofSeconds(row.sendIntervalSeconds()), EventRows.toBoundary(perimeter), zones);
  }
}
