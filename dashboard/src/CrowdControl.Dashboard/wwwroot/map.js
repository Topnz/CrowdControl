let map;
let mapDotNetReference
let outsideHeatLayer;
let zoneHeatLayers = new Map();
let selectedHeatZones = new Set();
let heatmapSnapshot = null;
let heatmapZones = [];
let eventLayer;
// The zones drawn by showEvent, by zoneId, so updateZoneLabels can change their text and colour
let zoneLayers = new Map();
let selectedMarker = null;
// Tells Leaflet when the map's element changes size (e.g. the card next to it grows), so the
// tiles fill the new size instead of leaving a grey edge
let mapResizeObserver = null;

// South-west and north-east corner of Denmark (Gedser to Skagen, Esbjerg to Bornholm)
const denmarkBounds = [[54.55, 8.07], [57.76, 15.20]];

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

    // Added before the heatmap, so the event's area and zones lie under the heatmap's dots
    eventLayer = L.layerGroup().addTo(map); // might need to be deleted
    outsideHeatLayer = L.layerGroup().addTo(map);
    zoneHeatLayers = new Map();
    selectedHeatZones = new Set();
};

// Centres the map on a point at a zoom level, e.g. a town picked in the search field
window.zoomTo = function (latitude, longitude, zoom) {
    if (map) {
        map.setView([latitude, longitude], zoom);
    }
};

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
    outsideHeatLayer = null;
    zoneHeatLayers = new Map();
    selectedHeatZones = new Set();
    heatmapSnapshot = null;
    heatmapZones = [];
    zoneLayers = new Map();
    selectedMarker = null;
};

// The zone colours: blue by default, amber from 90 % of the capacity, red over it (ID-27).
// The same values as --cc-info, --cc-warning and --cc-danger in theme.css.
const zoneColours = { none: '#1a73e8', ok: '#1a73e8', warning: '#fb8c00', over: '#f44335' };

// Draws an event's area (grey outline) and its zones (blue, with the name) and zooms the map to
// the area. Called again after a zone is created, so the layer is cleared first. By default both
// are non-interactive, so a click on them reaches the map, where polygonDrawing listens while a
// zone is being drawn. With clickableZones (Active Event, where nothing is drawn) a click on a
// zone or its name flies the map to the zone (zoomToZone) and scrolls the page's zone list to it
// (focusZoneInList).
// area and zones are GeoPointDto lists and ZoneDtos (camelCase).
window.showEvent = function (area, zones, clickableZones) {
    if (!map || !eventLayer) return;
    eventLayer.clearLayers();
    zoneLayers = new Map();

    heatmapZones = zones;
    selectedHeatZones.clear();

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
        }).bindTooltip(zone.name, { permanent: true, direction: 'center', interactive: !!clickableZones })
          .addTo(eventLayer);
        if (clickableZones) {
            // Flies the map to the zone and scrolls the list to it
            const focusZone = () => {
                window.zoomToZone(zone.zoneId);
                window.focusZoneInList(zone.zoneId);
            };
            
            const selectZone = () => {
                window.toggleHeatmapZone(zone.zoneId);
                focusZone();
            };

            zonePolygon.on('click', selectZone);
            zonePolygon.getTooltip().on('click', selectZone);
        }
        zoneLayers.set(zone.zoneId, zonePolygon);
    }

    map.fitBounds(areaPolygon.getBounds(), { padding: [20, 20] });

    if (heatmapSnapshot) {
        window.renderHeatmap(heatmapSnapshot);
    }
};

// Scrolls the zone list (.cc-zone-list) to the zone with id "zone-{zoneId}" and highlights it for
// a moment. Only the list scrolls, not the page, so the map stays where it is.
window.focusZoneInList = function (zoneId) {
    const item = document.getElementById(`zone-${zoneId}`);
    if (!item) return;

    const list = item.closest('.cc-zone-list');
    if (list) {
        const listTop = list.getBoundingClientRect().top;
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

window.selectZone = function (zoneId) {
    window.toggleHeatmapZone(zoneId);
    window.zoomToZone(zoneId);
}

// Changes the zones' labels and colours, e.g. "Hall A 452/500" in amber (Active Event page).
// labels is a list of { zoneId, text, level } with level "none", "ok", "warning" or "over";
// zones not in the list keep their label.
window.updateZoneLabels = function (labels) {
    for (const label of labels) {
        const zonePolygon = zoneLayers.get(label.zoneId);
        if (!zonePolygon) continue;
        const colour = zoneColours[label.level] ?? zoneColours.none;
        zonePolygon.setTooltipContent(label.text);
        zonePolygon.setStyle({ color: colour, fillColor: colour });
    }
};

function isPointInsideZone(lat, lon, polygon) {
    let inside = false;

    for (
        let i = 0, j = polygon.length - 1;
        i < polygon.length;
        j = i++
    ) {
        const xi = polygon[i].longitude;
        const yi = polygon[i].latitude;
        const xj = polygon[j].longitude;
        const yj = polygon[j].latitude;

        const intersects =
            ((yi > lat) !== (yj > lat)) &&
            (lon < (xj - xi) * (lat - yi) / (yj - yi) + xi);

        if (intersects) {
            inside = !inside;
        }
    }

    return inside;
}

// Draws a HeatmapSnapshotDto: one dot per grid cell in the middle of the cell, coloured by count
window.renderHeatmap = function (snapshot) {
    if (!snapshot)
        return;

    heatmapSnapshot = snapshot;

    if (!map || !outsideHeatLayer) 
        return;

    outsideHeatLayer.clearLayers();

    for (const layer of zoneHeatLayers.values()){
        map.removeLayer(layer)
    }

    zoneHeatLayers.clear();

    for (const zone of heatmapZones) {
        zoneHeatLayers.set(
            zone.zoneId,
            L.layerGroup()
        );
    }

    const groupedCells = new Map();

    for (const zone of heatmapZones) {
        groupedCells.set(zone.zoneId, [])
    }

    const outsideCells = [];

    const cells = Array.isArray(snapshot.cells)
    ? snapshot.cells
    : [];

    for (const cell of cells) {
        const lat = snapshot.minLat +
            (cell.y + 0.5) * snapshot.cellSizeLat;

        const lon = snapshot.minLon +
            (cell.x + 0.5) * snapshot.cellSizeLon;

        let insideAnyZone = false;

        for (const zone of heatmapZones) {
            if (isPointInsideZone(lat, lon, zone.area)) {
                groupedCells.get(zone.zoneId).push(cell);
                insideAnyZone = true;
            }
        }

        if (!insideAnyZone) {
            outsideCells.push(cell);
        }
    }

    // Every cell is scaled against the busiest cell in the snapshot, so a cell's size and colour
    // mean the same inside and outside zones. A zone's count is not a cell's maximum (and the
    // Api's v1 snapshot has no counts for the event's zones), so it cannot be used here.
    const maxCellCount = Math.max(1, ...cells.map(cell => cell.count ?? 0));

    renderHeatmapCells(
        outsideHeatLayer,
        outsideCells,
        snapshot,
        maxCellCount
    );

    for (const zone of heatmapZones) {
        renderHeatmapCells(
            zoneHeatLayers.get(zone.zoneId),
            groupedCells.get(zone.zoneId),
            snapshot,
            maxCellCount
        );
    }

    window.updateHeatmapVisibility();
};

function renderHeatmapCells(layer, cells, snapshot, maxCount) {
    if (!layer) return;

    maxCount = Math.max(1,maxCount);

    for (const cell of cells) {
        const lat = snapshot.minLat +
            (cell.y + 0.5) * snapshot.cellSizeLat;

        const lon = snapshot.minLon +
            (cell.x + 0.5) * snapshot.cellSizeLon;

        // 0..1, clamped so a dot never grows past 10 px or leaves the green-to-red scale
        const intensity = Math.min(1, Math.max(0, (cell.count ?? 0) / maxCount));
        const color = `hsl(${Math.round(120 * (1 - intensity))}, 90%, 45%)`;

        L.circleMarker([lat, lon], {
            radius: 4 + 6 * intensity,
            color,
            fillColor: color,
            fillOpacity: 0.7,
            weight: 1
        })
        .bindTooltip(`${cell.count}`)
        .addTo(layer);
    }
}


window.toggleHeatmapZone = function (zoneId) {
    if (selectedHeatZones.has(zoneId)){
        selectedHeatZones.delete(zoneId)
    }
    else {
        selectedHeatZones.add(zoneId)
    }

    window.updateHeatmapVisibility();
}

window.updateHeatmapVisibility = function () {
    if(!map || !outsideHeatLayer)
        return;

    const showAll = selectedHeatZones.size === 0;

    if(showAll) {
        outsideHeatLayer.addTo(map);
    }
    else {
        map.removeLayer(outsideHeatLayer);
    }

    for (const [zoneId, layer] of zoneHeatLayers) {
        if (showAll || selectedHeatZones.has(zoneId)) {
            layer.addTo(map);
        }
        else{
            map.removeLayer(layer);
        }
    }
}


window.clearHeatmapSelected = function () {
    selectedHeatZones.clear();
    window.updateHeatmapVisibility();
}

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

    function startDrawing(mapInstance, dotNetRef) {
        resetDrawing(mapInstance, dotNetRef);

        isDrawing = true;

        map.on('click', onMapClick);
        map.on('mousemove', onMouseMove);
    }

    function changePolygonDrawing(mapInstance, polygonPoints, dotNetRef) {
        resetDrawing(mapInstance, dotNetRef);

        points = [];
        markers = [];

        /* might be usefull later
        eventLayer.eachLayer(layer => {
            if (!(layer instanceof L.Polygon)) return;

            const existingCoordinates = layer.getLatLngs()[0];

            const matches = existingCoordinates.length === polygonPoints.length &&
            existingCoordinates.every((point, index) =>
                point.lat === polygonPoints[index][0] &&
                point.lng === polygonPoints[index][1]
            );

            if (matches) {
                eventLayer.removeLayer(layer);
            }
        });
        */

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
    

    function onMapClick(e) {
        if (!isDrawing) return;

        const point = e.latlng;
        
        if(selectedMarker !== null) {
            const index = markers.indexOf(selectedMarker);

            if (index !== -1) {
                selectedMarker.setLatLng(point);
                points[index] = {
                    latitude: point.lat,
                    longitude: point.lng
                };
            }

            selectedMarker.setStyle({
                color: '#2563eb',
                fillColor: '#ffffff'
            });

            selectedMarker = null;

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

    // A corner's marker. Clicking it selects it (red); the next click on the map moves it there.
    function addCornerMarker(latLng) {
        const marker = L.circleMarker(latLng, {
            radius: 5,
            color: '#2563eb',
            fillColor: '#ffffff',
            fillOpacity: 1
        });

        marker.addTo(drawingLayer);

        marker.on('click', function (e) {
            L.DomEvent.stopPropagation(e);

            // Deselect previously selected marker
            if (selectedMarker) {
                selectedMarker.setStyle({
                    color: '#2563eb',
                    fillColor: '#ffffff'
                });
            }

            selectedMarker = marker;

            // Highlight selected marker
            marker.setStyle({
                color: '#ef4444',
                fillColor: '#ef4444'
            });
        });

        return marker;
    }

    function onMouseMove(e) {
        if (!isDrawing || points.length === 0) return;

        const coordinates = points.map(p => [
            p.latitude,
            p.longitude
        ]);

        coordinates.push([
            e.latlng.lat,
            e.latlng.lng
        ]);

        if (previewLine) {
            drawingLayer.removeLayer(previewLine);
        }
    }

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
            color: '#2563eb',
            weight: 2,
            fillColor: '#3b82f6',
            fillOpacity: 0.2
        }).addTo(drawingLayer);
    }

    async function finishDrawing() {
        if (!isDrawing || points.length < 3) {
            return;
        }
        
        isDrawing = false;

        map.off('click', onMapClick);
        map.off('mousemove', onMouseMove);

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
        selectedMarker = null;
    }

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
        selectedMarker = null;

        if (drawingLayer) {
            drawingLayer.clearLayers();
        }
    }

    function clearDrawing() {
        if (drawingLayer) {
            drawingLayer.clearLayers();
        }

        points = [];
        markers = [];
        polygon = null;
        previewLine = null;
        // A corner selected for moving belongs to the drawing that just ended
        selectedMarker = null;
    }

    function removeLastPoint() {
        if(points.length === 0)
            return

        points.pop()
        const marker = markers.pop()
        

        if (marker && drawingLayer) {
            drawingLayer.removeLayer(marker);
        }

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

window.clearHeatmap = function () {
    if (!map || !outsideHeatLayer) return;

    heatmapSnapshot = null;

    outsideHeatLayer.clearLayers();

    for (const layer of zoneHeatLayers.values()) {
        layer.clearLayers();
    }
};