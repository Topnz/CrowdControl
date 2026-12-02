package dk.crowdcontrol.ingestion.startup;

import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.assertEquals;

/** {@link EventDbLogger#describe} shows host, port and database, never the query string. */
class EventDbLoggerTest
{
  @Test
  void describe_jdbcUrl_showsHostPortAndDatabase()
  {
    assertEquals("localhost:5433/eventdb",
        EventDbLogger.describe("jdbc:postgresql://localhost:5433/eventdb"));
  }

  @Test
  void describe_queryString_isLeftOut()
  {
    assertEquals("db.example.com/eventdb",
        EventDbLogger.describe("jdbc:postgresql://db.example.com/eventdb?user=x&password=secret"));
  }
}
