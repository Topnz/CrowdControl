package dk.crowdcontrol.ingestion.adapter.persistence;

import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.GeoPoint;

import java.sql.ResultSet;
import java.sql.SQLException;
import java.time.Instant;
import java.time.OffsetDateTime;
import java.time.ZoneOffset;
import java.util.List;
import java.util.UUID;

/**
 * Conversions between event-db's columns and the domain, so JdbcActiveEventRepository only
 * holds the SQL. The PostgreSQL driver reads and writes timestamptz as OffsetDateTime, not
 * Instant, and areas are stored as numbered corners (corner_no).
 */
final class EventRows
{
  private EventRows()
  {
  }

  /** One row of the events table, before the area and zones are added. */
  record EventRow(UUID id, String name, Instant startTime, Instant endTime, long sendIntervalSeconds)
  {
  }

  /** One corner of an area: event_perimeters or zone_boundaries, with the owner's ID. */
  record CornerRow(UUID ownerId, double latitude, double longitude)
  {
  }

  /** One row of the zones table. */
  record ZoneRow(UUID id, String name)
  {
  }

  /** @return the time as a UTC OffsetDateTime, which the driver can write to timestamptz */
  static OffsetDateTime toDb(Instant time)
  {
    return time.atOffset(ZoneOffset.UTC);
  }

  static EventRow eventRow(ResultSet rs, int rowNum) throws SQLException
  {
    return new EventRow(
        rs.getObject("id", UUID.class),
        rs.getString("name"),
        rs.getObject("start_time", OffsetDateTime.class).toInstant(),
        rs.getObject("end_time", OffsetDateTime.class).toInstant(),
        rs.getLong("send_interval_seconds"));
  }

  static CornerRow cornerRow(ResultSet rs, int rowNum) throws SQLException
  {
    return new CornerRow(
        rs.getObject("owner_id", UUID.class),
        rs.getDouble("latitude"),
        rs.getDouble("longitude"));
  }

  static ZoneRow zoneRow(ResultSet rs, int rowNum) throws SQLException
  {
    return new ZoneRow(rs.getObject("id", UUID.class), rs.getString("name"));
  }

  /**
   * @param corners the corners in corner_no order
   * @return the area; Boundary rejects fewer than 3 corners
   */
  static Boundary toBoundary(List<CornerRow> corners)
  {
    return new Boundary(corners.stream()
        .map(corner -> new GeoPoint(corner.latitude(), corner.longitude()))
        .toList());
  }
}
