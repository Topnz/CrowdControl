package dk.crowdcontrol.ingestion.startup;

import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.ApplicationArguments;
import org.springframework.boot.ApplicationRunner;
import org.springframework.context.annotation.Profile;
import org.springframework.stereotype.Component;

import java.net.URI;

/**
 * Logs which event-db ingestion-server uses (host, port and database, never the user or password),
 * like the Api logs "main-db: …". main-db and event-db have tables with the same names, so a wrong
 * port in the connection string would otherwise go unnoticed. Not used with "offline" (no event-db).
 */
@Component
@Profile("!offline")
class EventDbLogger implements ApplicationRunner
{
  private static final Logger log = LoggerFactory.getLogger(EventDbLogger.class);

  private final String jdbcUrl;

  /** @param jdbcUrl spring.datasource.url, e.g. jdbc:postgresql://localhost:5433/eventdb */
  EventDbLogger(@Value("${spring.datasource.url}") String jdbcUrl)
  {
    this.jdbcUrl = jdbcUrl;
  }

  @Override public void run(ApplicationArguments args)
  {
    log.info("event-db: {}", describe(jdbcUrl));
  }

  /**
   * @param jdbcUrl a JDBC URL
   * @return "host:port/database", or the URL without its query string if it cannot be parsed
   */
  static String describe(String jdbcUrl)
  {
    String withoutQuery = jdbcUrl.split("\\?", 2)[0];
    try
    {
      URI uri = URI.create(withoutQuery.replaceFirst("^jdbc:", ""));
      String port = uri.getPort() == -1 ? "" : ":" + uri.getPort();
      return uri.getHost() + port + uri.getPath();
    }
    catch (IllegalArgumentException e)
    {
      return withoutQuery;
    }
  }
}
