-- Copy of the active events from processing-server (ID-13), with their areas and zones.
-- Ended events are deleted by EndedEventCleaner (ID-39). Areas are stored as numbered
-- corners, the same shape as event_perimeters/zone_boundaries in main-db.
CREATE TABLE events (
    id                    uuid PRIMARY KEY,
    name                  text,
    start_time            timestamptz NOT NULL,
    end_time              timestamptz NOT NULL,
    send_interval_seconds integer     NOT NULL CHECK (send_interval_seconds >= 1),
    CHECK (end_time > start_time)
);
CREATE INDEX ix_events_end_time ON events (end_time);

CREATE TABLE event_perimeters (
    event_id  uuid             NOT NULL REFERENCES events (id) ON DELETE CASCADE,
    corner_no integer          NOT NULL,
    latitude  double precision NOT NULL,
    longitude double precision NOT NULL,
    PRIMARY KEY (event_id, corner_no)
);

CREATE TABLE zones (
    id       uuid PRIMARY KEY,
    event_id uuid NOT NULL REFERENCES events (id) ON DELETE CASCADE,
    name     text
);
CREATE INDEX ix_zones_event_id ON zones (event_id);

CREATE TABLE zone_boundaries (
    zone_id   uuid             NOT NULL REFERENCES zones (id) ON DELETE CASCADE,
    corner_no integer          NOT NULL,
    latitude  double precision NOT NULL,
    longitude double precision NOT NULL,
    PRIMARY KEY (zone_id, corner_no)
);
