let map;
let mapDotNetReference
let eventLayer;
// The event area's label with its participant count (updateAreaLabel), on its own layer so
// showEvent can redraw the area and zones without losing it
let areaLabelLayer;
let shownArea = null;
let areaLabelText = null;
// The zones drawn by showEvent, by zoneId, so updateZoneLabels can change their text and colour
let zoneLayers = new Map();
let selectedMarkers = [];
// Tells Leaflet when the map's element changes size (e.g. the card next to it grows), so the
// tiles fill the new size instead of leaving a grey edge
let mapResizeObserver = null;

// South-west and north-east corner of Denmark (Gedser to Skagen, Esbjerg to Bornholm)
const denmarkBounds = [[54.55, 8.07], [57.76, 15.20]];

// Draws the map in the element with id "map" (MapService.InitializeAsync). dotnetReference is the
// page's MapService, which map.js calls with a finished polygon (OnPolygonCompleted).
window.initMap = function (dotnetReference) {
    mapDotNetReference = dotnetReference

    // A map left over from the previous page would otherwise keep its layers and listeners
    window.disposeMap();

    // The whole of Denmark, Bornholm included, until a page zooms to an event or a town
    map = L.map('map').fitBounds(denmarkBounds);

    const mapInstance = map;
    mapResizeObserver = new ResizeObserver(() => mapInstance.invalidateSize());
    mapResizeObserver.observe(mapInstance.getContainer());

    // No "Leaflet" link in the corner (its BSD licence does not ask for one). The OpenStreetMap
    // credit below must stay: the ODbL and OSM's tile usage policy require it on the map.
    map.attributionControl.setPrefix(false);

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap contributors'
    }).addTo(map);

    eventLayer = L.layerGroup().addTo(map);
    areaLabelLayer = L.layerGroup().addTo(map);
};

// Centres the map on a point at a zoom level, e.g. a town picked in the search field
window.zoomTo = function (latitude, longitude, zoom) {
    if (map) {
        map.setView([latitude, longitude], zoom);
    }
};

// Removes the map and forgets everything drawn on it (MapService.DisposeAsync, and initMap before
// it draws a new one).
window.disposeMap = function () {
    if (mapResizeObserver) {
        mapResizeObserver.disconnect();
        mapResizeObserver = null;
    }
    if (map) {
        map.remove();
        map = null;
    }
    
    eventLayer = null;
    areaLabelLayer = null;
    shownArea = null;
    areaLabelText = null;
    zoneLayers = new Map();
    selectedMarkers = [];
};

// The zone colours: blue by default, amber from 90 % of the capacity, red over it (ID-27).
// The same values as --cc-info, --cc-warning and --cc-danger in theme.css.
const zoneColours = { none: '#1a73e8', ok: '#1a73e8', warning: '#fb8c00', over: '#f44335' };

// The drawing tool's colours (Create/Edit Event), the same blue and red as the zones: the outline
// and corners in blue, a selected corner in red.
const drawingColours = { line: zoneColours.ok, selected: zoneColours.over };

// Draws an event's area (grey outline) and its zones (blue, with the name) and zooms the map to
// the area. Called again after a zone is created, so the layer is cleared first. By default both
// are non-interactive, so a click on them reaches the map, where polygonDrawing listens while a
// zone is being drawn. With clickableZones (Active Event and History, where nothing is drawn) a click on a
// zone or its name flies the map to the zone (zoomToZone) and scrolls the page's zone list to it
// (focusZoneInList).
// area and zones are GeoPointDto lists and ZoneDtos (camelCase).
window.showEvent = function (area, zones, clickableZones) {
    if (!map || !eventLayer) return;
    eventLayer.clearLayers();
    zoneLayers = new Map();

    shownArea = area;

    const toLatLngs = points => points.map(point => [point.latitude, point.longitude]);

    const areaPolygon = L.polygon(toLatLngs(area), {
        interactive: false,
        color: '#737373',
        weight: 2,
        dashArray: '6 4',
        fillColor: '#737373',
        fillOpacity: 0.05
    }).addTo(eventLayer);

    for (const zone of zones) {
        const zonePolygon = L.polygon(toLatLngs(zone.area), {
            interactive: !!clickableZones,
            color: zoneColours.none,
            weight: 2,
            fillColor: zoneColours.none,
            fillOpacity: 0.15
        }).bindTooltip(zoneLabelContent(zone.name, null),
            { permanent: true, direction: 'center', interactive: !!clickableZones, className: 'cc-zone-label' })
          .addTo(eventLayer);
        if (clickableZones) {
            // Flies the map to the zone and scrolls the list to it
            const focusZone = () => {
                window.zoomToZone(zone.zoneId);
                window.focusZoneInList(zone.zoneId);
            };

            zonePolygon.on('click', focusZone);
            zonePolygon.getTooltip().on('click', focusZone);
        }
        zoneLayers.set(zone.zoneId, zonePolygon);
    }

    map.fitBounds(areaPolygon.getBounds(), { padding: [20, 20] });

    window.updateAreaLabel(areaLabelText);
};

// Scrolls the zone list (.cc-zone-list on Active Event, .cc-zone-table on History) to the zone with
// id "zone-{zoneId}" and highlights it for a moment. Only the list scrolls, not the page, so the
// map stays where it is. A table's sticky header is left out, so the row is not hidden under it.
window.focusZoneInList = function (zoneId) {
    const item = document.getElementById(`zone-${zoneId}`);
    if (!item) return;

    const list = item.closest('.cc-zone-list, .cc-zone-table');
    if (list) {
        const header = list.querySelector('thead');
        const listTop = list.getBoundingClientRect().top + (header ? header.getBoundingClientRect().height : 0);
        const itemTop = item.getBoundingClientRect().top;
        const padding = parseFloat(getComputedStyle(list).paddingTop) || 0;
        const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        list.scrollTo({
            top: list.scrollTop + itemTop - listTop - padding,
            behavior: reduceMotion ? 'auto' : 'smooth'
        });
    }

    // Restarted if the same zone is clicked again while it is still highlighted
    item.classList.remove('cc-zone--focused');
    void item.offsetWidth;
    item.classList.add('cc-zone--focused');
    clearTimeout(item.focusTimer);
    item.focusTimer = setTimeout(() => item.classList.remove('cc-zone--focused'), 2000);
};

// Zooms the map to one zone when it is clicked in the zone list or on the map. flyToBounds pans
// and zooms smoothly, so the organizer sees where in the area the zone is; fitBounds would jump
// when the zoom changes by more than 4 levels. With reduced motion it jumps, like the list.
window.zoomToZone = function (zoneId) {
    const zonePolygon = zoneLayers.get(zoneId);
    if (!map || !zonePolygon) return;

    const options = { padding: [40, 40], maxZoom: 19 };
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        map.fitBounds(zonePolygon.getBounds(), options);
    } else {
        map.flyToBounds(zonePolygon.getBounds(), { ...options, duration: 0.8 });
    }
};

// A zone's label: the name on the first line and, when there is one, the count on the second
// (e.g. "452/500"). Built with textContent, since Leaflet would read a string as HTML and the
// name is typed by the organizer.
function zoneLabelContent(name, count) {
    const label = document.createElement('div');
    const nameLine = document.createElement('div');
    nameLine.className = 'cc-zone-label__name';
    nameLine.textContent = name;
    label.appendChild(nameLine);
    if (count) {
        const countLine = document.createElement('div');
        countLine.className = 'cc-zone-label__count';
        countLine.textContent = count;
        label.appendChild(countLine);
    }
    return label;
}

// Changes the zones' labels and colours, e.g. "Hall A" over "452/500" in amber (Active Event page).
// labels is a list of { zoneId, name, count, level } with count null before the first snapshot
// and level "none", "ok", "warning" or "over"; zones not in the list keep their label.
window.updateZoneLabels = function (labels) {
    for (const label of labels) {
        const zonePolygon = zoneLayers.get(label.zoneId);
        if (!zonePolygon) continue;
        const colour = zoneColours[label.level] ?? zoneColours.none;
        zonePolygon.setTooltipContent(zoneLabelContent(label.name, label.count));
        zonePolygon.setStyle({ color: colour, fillColor: colour });
    }
};

// Shows the event area's participant count, e.g. "Event area 812", above the area's northernmost
// corner, so it never covers a zone's label. Neutral, since the area has no capacity (ID-20).
// null removes it, e.g. before the first snapshot or when the event has ended.
window.updateAreaLabel = function (text) {
    areaLabelText = text;
    if (!map || !areaLabelLayer) return;
    areaLabelLayer.clearLayers();
    if (!text || !shownArea || shownArea.length === 0) return;

    const top = shownArea.reduce((north, point) => point.latitude > north.latitude ? point : north);
    L.tooltip({ permanent: true, direction: 'top', className: 'cc-area-label' })
        .setLatLng([top.latitude, top.longitude])
        .setContent(text)
        .addTo(areaLabelLayer);
};

// Shows or hides the map's labels, the zones' and the event area's (Active Event's "Map labels"
// switch, ID-20). The choice is remembered in this browser and only applied where a page calls
// apply, so Edit Event always shows the zones' names. A class on the map's element hides them,
// so they stay hidden when showEvent redraws or a snapshot changes their text.
window.mapLabels = (function () {
    const storageKey = 'cc-map-labels';

    function isVisible() {
        try {
            return window.localStorage.getItem(storageKey) !== 'hidden';
        } catch {
            return true;    // localStorage can be blocked (e.g. some private windows)
        }
    }

    function apply() {
        if (map) {
            map.getContainer().classList.toggle('cc-map--labels-hidden', !isVisible());
        }
    }

    function setVisible(visible) {
        try {
            window.localStorage.setItem(storageKey, visible ? 'shown' : 'hidden');
        } catch {
            // not remembered; the map still changes for this visit
        }
        if (map) {
            map.getContainer().classList.toggle('cc-map--labels-hidden', !visible);
        }
    }

    return { isVisible, apply, setVisible };
})();

// Draws a polygon on the map
window.polygonDrawing = (function () {

    let map = null;
    let dotNetReference = null;

    let points = [];
    let markers = [];

    let polygon = null;
    let previewLine = null;

    let drawingLayer = null;
    let isDrawing = false;

    // Starts on a fresh layer: the previous drawing's layer is removed from its map (it may be
    // a map from an earlier page), and the listeners are taken off before they are added again,
    // so restarting after an error neither piles up empty layers nor adds a corner twice per click
    function resetDrawing(mapInstance, dotNetRef) {
        if (map) {
            map.off('click', onMapClick);
            map.off('mousemove', onMouseMove);
        }

        clearDrawing();
        if (drawingLayer) {
            drawingLayer.remove();
        }

        map = mapInstance;
        dotNetReference = dotNetRef;
        drawingLayer = L.featureGroup().addTo(map);
    }

    // Starts a new polygon: each click on the map adds a corner (Draw event area, Draw zone).
    function startDrawing(mapInstance, dotNetRef) {
        resetDrawing(mapInstance, dotNetRef);

        isDrawing = true;

        map.on('click', onMapClick);
        map.on('mousemove', onMouseMove);
    }

    // Starts editing an existing polygon (an event's area or a zone on Edit Event).
    function changePolygonDrawing(mapInstance, polygonPoints, dotNetRef) {
        resetDrawing(mapInstance, dotNetRef);

        points = [];
        markers = [];

        // The saved corners become movable markers, like corners clicked while drawing (Edit Event)
        polygonPoints.forEach(point => {
            points.push({
                latitude: point.latitude,
                longitude: point.longitude
            });
            markers.push(addCornerMarker([point.latitude, point.longitude]));
        });

        // Kept in polygon, so updatePolygon replaces it when a corner moves instead of drawing a second one
        updatePolygon();

        isDrawing = true;

        map.on('click', onMapClick);
        map.on('mousemove', onMouseMove);
    }
    

    // A click on the map while drawing: moves the selected corner, adds a corner between the two
    // selected neighbours, or else adds a corner after the last one.
    function onMapClick(e) {
        if (!isDrawing) return;

        const point = e.latlng;

        if(selectedMarkers.length === 2){
            const indexA = markers.indexOf(selectedMarkers[0]);
            const indexB = markers.indexOf(selectedMarkers[1]);

            if(indexA !== -1 && indexB !== -1 && areNeighbours(indexA, indexB)){

                // Between two corners next to each other in the list, or after the last corner
                // when the two are the last and the first (the edge that closes the polygon)
                const insertIndex = Math.abs(indexA - indexB) === 1 ? Math.max(indexA, indexB) : points.length;

                points.splice(insertIndex, 0, {
                    latitude: point.lat,
                    longitude: point.lng
                });

                const newMarker = addCornerMarker(point);

                markers.splice(insertIndex, 0, newMarker);
            }

            clearMarkerSelection();
            updatePolygon();
            return;
        }
        if(selectedMarkers.length === 1) {
            const marker = selectedMarkers[0];
            const index = markers.indexOf(marker);

            if (index !== -1) {
                marker.setLatLng(point);
                points[index] = {
                    latitude: point.lat,
                    longitude: point.lng
                };
            }

            marker.setStyle({
                color: drawingColours.line,
                fillColor: '#ffffff'
            });

            clearMarkerSelection();
            updatePolygon();
            return;
        }

        points.push({
            latitude: point.lat,
            longitude: point.lng
        });

        markers.push(addCornerMarker(point));

        updatePolygon();
    }

    function clearMarkerSelection(){
        selectedMarkers.forEach(marker => {
            marker.setStyle({
                color: drawingColours.line,
                fillColor: '#ffffff'
            });
        });

        selectedMarkers = [];
    }

    // A corner's marker. Clicking it selects it (red), and the next click on the map moves it there.
    // Clicking a neighbouring corner too selects both, and the next click on the map adds a corner
    // between them (onMapClick).
    function addCornerMarker(latLng) {
        const marker = L.circleMarker(latLng, {
            radius: 5,
            color: drawingColours.line,
            fillColor: '#ffffff',
            fillOpacity: 1
        });

        marker.addTo(drawingLayer);

        marker.on('click', function (e) {
            L.DomEvent.stopPropagation(e);

            const index = markers.indexOf(marker);
            if(index === -1){
                return;
            }
            
            if(selectedMarkers.length === 0){
                selectedMarkers.push(marker)
            }
            else if(selectedMarkers.length === 1){
                const firstIndex = markers.indexOf(selectedMarkers[0]);

                if(areNeighbours(index, firstIndex)){
                    selectedMarkers.push(marker);
                } 
                else {
                    selectedMarkers = [marker];
                }
            }
            else {
                selectedMarkers = [marker];
            }

            markers.forEach(m => {
                const selected = selectedMarkers.includes(m);

                // Highlight selected marker
                m.setStyle({
                    color: selected ? drawingColours.selected : drawingColours.line,
                    fillColor: selected ? drawingColours.selected : '#ffffff'
                });
            })
        });

        return marker;
    }

    // While drawing, a dashed line shows where the next click puts a corner: from the last corner
    // to the mouse and, from 2 corners, on to the first corner, since the polygon closes there.
    // Not shown while a corner is selected, since the next click then moves or inserts a corner.
    function onMouseMove(e) {
        removePreviewLine();
        if (!isDrawing || points.length === 0 || selectedMarkers.length > 0) return;

        const last = points[points.length - 1];
        const coordinates = [
            [last.latitude, last.longitude],
            [e.latlng.lat, e.latlng.lng]
        ];
        if (points.length >= 2) {
            coordinates.push([points[0].latitude, points[0].longitude]);
        }

        previewLine = L.polyline(coordinates, {
            interactive: false,
            color: drawingColours.line,
            weight: 2,
            dashArray: '6 6'
        }).addTo(drawingLayer);
    }

    function removePreviewLine() {
        if (previewLine && drawingLayer) {
            drawingLayer.removeLayer(previewLine);
        }
        previewLine = null;
    }

    // Whether two corners are neighbours on the polygon. The last and the first corner are
    // neighbours too, since the polygon is closed between them.
    function areNeighbours(indexA, indexB) {
        const distance = Math.abs(indexA - indexB);
        return distance === 1 || (points.length >= 3 && distance === points.length - 1);
    }

    // Draws the polygon through the corners again (from 2 corners; with 2 it is a line).
    function updatePolygon() {
        if (previewLine) {
            drawingLayer.removeLayer(previewLine);
            previewLine = null;
        }

        if (polygon) {
            drawingLayer.removeLayer(polygon);
            polygon = null;
        }

        if (points.length < 2) return;

        const coordinates = points.map(p => [
            p.latitude,
            p.longitude
        ]);

        polygon = L.polygon(coordinates, {
            interactive: false,
            color: drawingColours.line,
            weight: 2,
            fillColor: drawingColours.line,
            fillOpacity: 0.2
        }).addTo(drawingLayer);
    }

    // Ends the drawing with at least 3 corners and sends them to MapService.OnPolygonCompleted.
    async function finishDrawing() {
        if (!isDrawing || points.length < 3) {
            return;
        }
        
        isDrawing = false;

        map.off('click', onMapClick);
        map.off('mousemove', onMouseMove);
        removePreviewLine();

        // The corners in the order they were clicked. The first corner is not repeated at the end:
        // Polygon in contracts/schemas/shared/common.v1.json is closed automatically.
        const coordinates = [...points];

        // Send coordinates to C#
        await dotNetReference.invokeMethodAsync(
            'OnPolygonCompleted',
            coordinates
        );

        points = [];
        markers = [];
        polygon = null;
        previewLine = null;
        // A corner selected for moving belongs to the drawing that just ended
        selectedMarkers = [];
    }

    // Ends the drawing without sending anything and removes it from the map.
    function cancelDrawing() {
        if (map) {
            map.off('click', onMapClick);
            map.off('mousemove', onMouseMove);
        }

        isDrawing = false;
        points = [];
        markers = [];
        polygon = null;
        previewLine = null;
        // A corner selected for moving belongs to the drawing that just ended
        selectedMarkers = [];

        if (drawingLayer) {
            drawingLayer.clearLayers();
        }
    }

    // Removes the drawing's corners and polygon, before a new drawing starts (resetDrawing).
    function clearDrawing() {
        if (drawingLayer) {
            drawingLayer.clearLayers();
        }

        points = [];
        markers = [];
        polygon = null;
        previewLine = null;
        // A corner selected for moving belongs to the drawing that just ended
        selectedMarkers = [];
    }

    // Removes the corner added last.
    function removeLastPoint() {
        if(points.length === 0)
            return

        points.pop()
        const marker = markers.pop()
        

        if (marker && drawingLayer) {
            drawingLayer.removeLayer(marker);
        }
        clearMarkerSelection()
        updatePolygon()
    }

    return {
        startDrawing,
        changePolygonDrawing,
        finishDrawing,
        cancelDrawing,
        removeLastPoint
    };

})();

// The functions MapService calls; they draw on the current map and answer the current page.
window.startPolygonDrawing = function () {
    window.polygonDrawing.startDrawing(
        map,
        mapDotNetReference
    );
};


window.changePolygonDrawing = function (polygonPoints) {
    window.polygonDrawing.changePolygonDrawing(
        map,
        polygonPoints,
        mapDotNetReference
    )
}

window.finishPolygonDrawing = function () {
    return window.polygonDrawing.finishDrawing();
};

window.cancelPolygonDrawing = function () {
    window.polygonDrawing.cancelDrawing();
};

window.removeLastPoint = function () {
    window.polygonDrawing.removeLastPoint();
}
