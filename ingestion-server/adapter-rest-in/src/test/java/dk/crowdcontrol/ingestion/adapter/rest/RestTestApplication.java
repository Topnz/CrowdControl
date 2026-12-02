package dk.crowdcontrol.ingestion.adapter.rest;

import org.springframework.boot.autoconfigure.SpringBootApplication;

/**
 * Only for tests: @WebMvcTest looks for a @SpringBootConfiguration in the test's package or above,
 * and the real application class lives in bootstrap, which this module must not depend on.
 */
@SpringBootApplication
class RestTestApplication
{
}
