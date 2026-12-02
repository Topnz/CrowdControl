package dk.crowdcontrol.ingestion.config;

import org.springframework.context.annotation.Configuration;
import org.springframework.scheduling.annotation.EnableScheduling;

/** Turns on @Scheduled, used by EndedEventCleaner (ID-39). */
@Configuration
@EnableScheduling
class SchedulingConfig
{
}
