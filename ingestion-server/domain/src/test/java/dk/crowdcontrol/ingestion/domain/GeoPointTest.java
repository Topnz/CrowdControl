package dk.crowdcontrol.ingestion.domain;

import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

/** Tests {@link GeoPoint}'s ranges: latitude -90 to 90 and longitude -180 to 180, both ends included. */
class GeoPointTest
{
  @ParameterizedTest
  @CsvSource({"-90, -180", "90, 180", "0, 0", "55.68, 12.57"})
  void coordinatesWithinTheRangesAreKept(double latitude, double longitude)
  {
    GeoPoint point = new GeoPoint(latitude, longitude);

    assertEquals(latitude, point.getLatitude());
    assertEquals(longitude, point.getLongitude());
  }

  @ParameterizedTest
  @ValueSource(doubles = {-90.0001, 90.0001, 500})
  void latitudeOutsideItsRangeIsRejected(double latitude)
  {
    assertThrows(IllegalArgumentException.class, () -> new GeoPoint(latitude, 0));
  }

  @ParameterizedTest
  @ValueSource(doubles = {-180.0001, 180.0001})
  void longitudeOutsideItsRangeIsRejected(double longitude)
  {
    assertThrows(IllegalArgumentException.class, () -> new GeoPoint(0, longitude));
  }
}
