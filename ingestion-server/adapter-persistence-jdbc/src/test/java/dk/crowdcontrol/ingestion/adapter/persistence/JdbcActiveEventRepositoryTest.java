package dk.crowdcontrol.ingestion.adapter.persistence;

import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import dk.crowdcontrol.ingestion.domain.Zone;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.jdbc.test.autoconfigure.AutoConfigureTestDatabase;
import org.springframework.boot.jdbc.test.autoconfigure.JdbcTest;
import org.springframework.boot.testcontainers.service.connection.ServiceConnection;
import org.springframework.context.annotation.Import;
import org.springframework.jdbc.core.simple.JdbcClient;
import org.testcontainers.junit.jupiter.Container;
import org.testcontainers.junit.jupiter.Testcontainers;
import org.testcontainers.postgresql.PostgreSQLContainer;

import java.time.Duration;
import java.time.Instant;
import java.util.Comparator;
import java.util.List;
import java.util.Set;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

/**
 * Tests {@link JdbcActiveEventRepository} against a real PostgreSQL (the same postgres:17 image
 * as event-db in docker-compose), with the tables created by the Flyway migration. Requires Docker.
 */
@JdbcTest
@AutoConfigureTestDatabase(replace = AutoConfigureTestDatabase.Replace.NONE)
@Testcontainers
@Import(JdbcActiveEventRepository.class)
class JdbcActiveEventRepositoryTest
{
  @Container
  @ServiceConnection
  static final PostgreSQLContainer POSTGRES = new PostgreSQLContainer("postgres:17");

  private static final Instant START = Instant.parse("2026-07-01T10:00:00Z");
  private static final Instant END = Instant.parse("2026-07-01T22:00:00Z");

  @Autowired JdbcActiveEventRepository repository;
  @Autowired JdbcClient jdbc;

  @Test
  void createOrReplace_thenFindById_returnsTheSameEvent()
  {
    Event event = event(UUID.randomUUID(), "Roskilde", END,
        List.of(zone("Arena", 55.01), zone("Orange", 55.05)));

    repository.createOrReplace(event);
    Event found = repository.findById(event.getId()).orElseThrow();

    assertEquals(event.getId(), found.getId());
    assertEquals("Roskilde", found.getName());
    assertEquals(START, found.getStartTime());
    assertEquals(END, found.getEndTime());
    assertEquals(Duration.ofSeconds(10), found.getSendInterval());
    assertCorners(event.getPerimeter(), found.getPerimeter());
    assertZones(event.getZones(), found.getZones());
  }

  @Test
  void findById_unknownId_isEmpty()
  {
    assertTrue(repository.findById(UUID.randomUUID()).isEmpty());
  }

  @Test
  void createOrReplace_existingEvent_replacesFieldsAndZones()
  {
    UUID id = UUID.randomUUID();
    repository.createOrReplace(event(id, "Old name", END, List.of(zone("A", 55.01), zone("B", 55.05))));

    Zone onlyZone = zone("C", 55.03);
    repository.createOrReplace(event(id, "New name", END.plus(Duration.ofHours(1)), List.of(onlyZone)));
    Event found = repository.findById(id).orElseThrow();

    assertEquals("New name", found.getName());
    assertEquals(END.plus(Duration.ofHours(1)), found.getEndTime());
    assertZones(List.of(onlyZone), found.getZones());
    assertEquals(1, count("zones"));
    assertEquals(4, count("zone_boundaries"));
  }

  @Test
  void findAllIds_returnsTheIdOfEveryStoredEvent()
  {
    // @JdbcTest rolls every test back, so the table starts empty
    assertTrue(repository.findAllIds().isEmpty());
    UUID first = UUID.randomUUID();
    UUID second = UUID.randomUUID();
    repository.createOrReplace(event(first, "Roskilde", END, List.of(zone("A", 55.01))));
    repository.createOrReplace(event(second, "Smukfest", END, List.of()));

    assertEquals(Set.of(first, second), repository.findAllIds());
  }

  @Test
  void delete_removesTheEventWithItsCornersAndZones()
  {
    Event event = event(UUID.randomUUID(), "Gone", END, List.of(zone("A", 55.01)));
    repository.createOrReplace(event);

    repository.delete(event.getId());

    assertTrue(repository.findById(event.getId()).isEmpty());
    assertEquals(0, count("events"));
    assertEquals(0, count("event_perimeters"));
    assertEquals(0, count("zones"));
    assertEquals(0, count("zone_boundaries"));
  }

  @Test
  void deleteEndedBefore_deletesOnlyEventsThatEndedBeforeTheTime()
  {
    Instant now = END;
    Event ended = event(UUID.randomUUID(), "Ended", now.minusSeconds(1), List.of(zone("A", 55.01)));
    Event endsNow = event(UUID.randomUUID(), "Ends now", now, List.of());
    Event running = event(UUID.randomUUID(), "Running", now.plus(Duration.ofHours(2)), List.of());
    repository.createOrReplace(ended);
    repository.createOrReplace(endsNow);
    repository.createOrReplace(running);

    int deleted = repository.deleteEndedBefore(now);

    assertEquals(1, deleted);
    assertTrue(repository.findById(ended.getId()).isEmpty());
    assertTrue(repository.findById(endsNow.getId()).isPresent());
    assertTrue(repository.findById(running.getId()).isPresent());
    assertEquals(0, count("zones"));
  }

  private int count(String table)
  {
    return jdbc.sql("SELECT count(*) FROM " + table).query(Integer.class).single();
  }

  /** An event from START to the given end, with a five-cornered area, so the order matters. */
  private static Event event(UUID id, String name, Instant end, List<Zone> zones)
  {
    Boundary area = new Boundary(List.of(
        new GeoPoint(55.00, 12.00),
        new GeoPoint(55.00, 12.10),
        new GeoPoint(55.05, 12.15),
        new GeoPoint(55.10, 12.10),
        new GeoPoint(55.10, 12.00)));
    return new Event(id, name, START, end, Duration.ofSeconds(10), area, zones);
  }

  /** A small square zone whose south-west corner is at the given latitude. */
  private static Zone zone(String name, double south)
  {
    return new Zone(UUID.randomUUID(), name, new Boundary(List.of(
        new GeoPoint(south, 12.02),
        new GeoPoint(south, 12.04),
        new GeoPoint(south + 0.02, 12.04),
        new GeoPoint(south + 0.02, 12.02))));
  }

  private static void assertCorners(Boundary expected, Boundary actual)
  {
    List<GeoPoint> e = expected.getGeoPoints(), a = actual.getGeoPoints();
    assertEquals(e.size(), a.size());
    for (int i = 0; i < e.size(); i++)
    {
      assertEquals(e.get(i).getLatitude(), a.get(i).getLatitude());
      assertEquals(e.get(i).getLongitude(), a.get(i).getLongitude());
    }
  }

  /** Zones are compared by ID, since the repository does not keep the zones' order. */
  private static void assertZones(List<Zone> expected, List<Zone> actual)
  {
    List<Zone> e = expected.stream().sorted(Comparator.comparing(Zone::getId)).toList();
    List<Zone> a = actual.stream().sorted(Comparator.comparing(Zone::getId)).toList();
    assertEquals(e.size(), a.size());
    for (int i = 0; i < e.size(); i++)
    {
      assertEquals(e.get(i).getId(), a.get(i).getId());
      assertEquals(e.get(i).getName(), a.get(i).getName());
      assertCorners(e.get(i).getBoundary(), a.get(i).getBoundary());
    }
  }
}
