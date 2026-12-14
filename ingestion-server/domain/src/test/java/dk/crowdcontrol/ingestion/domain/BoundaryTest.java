package dk.crowdcontrol.ingestion.domain;

import org.junit.jupiter.api.Test;

import java.util.ArrayList;
import java.util.List;

import static org.junit.jupiter.api.Assertions.*;

/**
 * Tests {@link Boundary}: at least 3 corners, and which points lie inside. A point exactly on an
 * edge is left out on purpose: Path2D does not promise either answer (see {@link Boundary#contains}).
 */
class BoundaryTest
{
  @Test
  void noCornersAreRejected()
  {
    assertThrows(IllegalArgumentException.class, () -> new Boundary(null));
    assertThrows(IllegalArgumentException.class, () -> new Boundary(List.of()));
  }

  @Test
  void twoCornersAreRejected()
  {
    List<GeoPoint> corners = List.of(new GeoPoint(0, 0), new GeoPoint(1, 1));

    assertThrows(IllegalArgumentException.class, () -> new Boundary(corners));
  }

  @Test
  void threeCornersAreKeptInOrder()
  {
    List<GeoPoint> corners = List.of(new GeoPoint(0, 0), new GeoPoint(0, 1), new GeoPoint(1, 1));

    assertEquals(corners, new Boundary(corners).getGeoPoints());
  }

  @Test
  void changingTheListAfterwardsDoesNotChangeTheBoundary()
  {
    List<GeoPoint> corners = new ArrayList<>(List.of(new GeoPoint(0, 0), new GeoPoint(0, 1), new GeoPoint(1, 1)));
    Boundary boundary = new Boundary(corners);

    corners.add(new GeoPoint(1, 0));

    assertEquals(3, boundary.getGeoPoints().size());
  }

  @Test
  void pointInsideIsContained()
  {
    assertTrue(square().contains(new GeoPoint(0.5, 0.5)));
  }

  @Test
  void pointOutsideIsNotContained()
  {
    assertFalse(square().contains(new GeoPoint(1.5, 0.5)));
  }

  @Test
  void pointInTheMissingCornerOfAnLIsNotContained()
  {
    // An L: the square (0,0)-(2,2) without its north-east quarter (1,1)-(2,2)
    Boundary l = new Boundary(List.of(
        new GeoPoint(0, 0), new GeoPoint(0, 2), new GeoPoint(1, 2),
        new GeoPoint(1, 1), new GeoPoint(2, 1), new GeoPoint(2, 0)));

    assertTrue(l.contains(new GeoPoint(0.5, 1.5)));
    assertTrue(l.contains(new GeoPoint(1.5, 0.5)));
    assertFalse(l.contains(new GeoPoint(1.5, 1.5)));
  }

  /** The square from (0, 0) to (1, 1). */
  private static Boundary square()
  {
    return new Boundary(List.of(new GeoPoint(0, 0), new GeoPoint(0, 1), new GeoPoint(1, 1), new GeoPoint(1, 0)));
  }
}
