using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Services;

// Draws the map (Leaflet via map.js): the event's area and zones, their participant counts as
// labels, and the drawing tools. It starts the heatmap feed for pages with live data; the page
// itself listens to the feed. Whether the feed is SignalR or a fake is decided in Program.cs.
public class MapService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private readonly IHeatmapFeed _feed;
    private bool _mapInitialized;
    private DotNetObjectReference<MapService>? _dotNetReference;
    public event Action<List<GeoPointDto>>? PolygonCompleted;

    public MapService(IJSRuntime js, IHeatmapFeed feed)
    {
        _js = js;
        _feed = feed;
    }

    /// <param name="startHeatmapFeed">False on a page without live data, e.g. History, so no
    /// SignalR connection is opened.</param>
    public async Task InitializeAsync(bool startHeatmapFeed = true)
    {
        // Kept when the map is drawn again after RemoveMapAsync
        _dotNetReference ??= DotNetObjectReference.Create(this);

        if (!_mapInitialized)
        {
            await _js.InvokeVoidAsync("initMap", _dotNetReference);
            _mapInitialized = true;
        }

        if (startHeatmapFeed)
        {
            await _feed.StartAsync();
        }
    }

    /// <summary>
    /// Removes the map but keeps the heatmap feed running, e.g. while a page fetches another event
    /// and shows "Fetching data…" instead of the map. <see cref="InitializeAsync"/> with
    /// startHeatmapFeed false draws it again.
    /// </summary>
    public async Task RemoveMapAsync()
    {
        _mapInitialized = false;
        await _js.InvokeVoidAsync("disposeMap");
    }

    /// <summary>
    /// Draws the event's area and zones and zooms the map to the area (showEvent in map.js).
    /// Call it again after a zone is created to redraw the zones.
    /// </summary>
    /// <param name="clickableZones">
    /// True on Active Event: a click on a zone jumps to it in the zone list. False where zones are
    /// drawn, so a click on a zone reaches the map's drawing.
    /// </param>
    public async Task ShowEventAsync(EventDto eventToShow, bool clickableZones = false)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("showEvent", eventToShow.Area, eventToShow.Zones, clickableZones);
        }
    }

    /// <summary>Zooms the map to one of the shown zones (zoomToZone in map.js).</summary>
    public async Task SelectZoneAsync(Guid zoneId)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("zoomToZone", zoneId.ToString());
        }
    }

    /// <summary>Centres the map on a point at a zoom level (zoomTo in map.js), e.g. a searched town.</summary>
    public async Task ZoomToAsync(double latitude, double longitude, int zoom)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("zoomTo", latitude, longitude, zoom);
        }
    }

    /// <summary>
    /// Shows the event area's participant count as a neutral label above the area
    /// (updateAreaLabel in map.js); null removes it. Kept when <see cref="ShowEventAsync"/> redraws.
    /// </summary>
    public async Task UpdateAreaLabelAsync(string? text)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("updateAreaLabel", text);
        }
    }

    /// <summary>
    /// Changes the zones' labels and colours on the map (updateZoneLabels in map.js), after
    /// <see cref="ShowEventAsync"/> has drawn them.
    /// </summary>
    public async Task UpdateZoneLabelsAsync(IEnumerable<ZoneLabel> labels)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("updateZoneLabels", labels);
        }
    }

    /// <summary>Whether the map's labels are shown: the choice remembered in this browser (mapLabels in map.js).</summary>
    public async Task<bool> GetLabelsVisibleAsync() =>
        await _js.InvokeAsync<bool>("mapLabels.isVisible");

    /// <summary>
    /// Shows or hides the map's labels as remembered in this browser (Active Event only, so other
    /// pages always show the zones' names). Call it after <see cref="InitializeAsync"/>.
    /// </summary>
    public async Task ApplyLabelsVisibilityAsync()
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("mapLabels.apply");
        }
    }

    /// <summary>Shows or hides the map's labels and remembers the choice in this browser.</summary>
    public async Task SetLabelsVisibleAsync(bool visible) =>
        await _js.InvokeVoidAsync("mapLabels.setVisible", visible);

    public async ValueTask DisposeAsync()
    {
        // Everything that belongs to this page is removed before the first await: Blazor disposes
        // the old page and then runs the new page's OnAfterRenderAsync without waiting for this
        // method, so anything done after an await would hit the new page's map and reference.
        _mapInitialized = false;
        DotNetObjectReference<MapService>? dotNetReference = _dotNetReference;
        _dotNetReference = null;
        await _js.InvokeVoidAsync("disposeMap");
        dotNetReference?.Dispose();
        await _feed.DisposeAsync();
    }

    [JSInvokable]
    public Task OnPolygonCompleted(List<GeoPointDto> coordinates)
    {
        PolygonCompleted?.Invoke(coordinates);

        return Task.CompletedTask;
    }

    public Task StartPolygonDrawingAsync()
    {
        return _js.InvokeVoidAsync(
            "startPolygonDrawing"
        ).AsTask();
    }

    public async Task FinishPolygonDrawingAsync()
    {
        await _js.InvokeVoidAsync("finishPolygonDrawing");
    }

    public Task CancelPolygonDrawingAsync()
    {
        return _js.InvokeVoidAsync(
            "cancelPolygonDrawing"
        ).AsTask();
    }

    public Task RemoveLastPointAsync()
    {
        return _js.InvokeVoidAsync(
            "removeLastPoint"
        ).AsTask();
    }

    public Task ChangePolygonDrawing(List<GeoPointDto> polygon)
    {
        return _js.InvokeVoidAsync(
            "changePolygonDrawing",
            polygon
        ).AsTask();
    }
}

/// <summary>
/// A zone's label on the map: the name on the first line, the count (e.g. "452/500") on the second,
/// or null for no count yet, and "none", "ok", "warning" or "over" for the colour.
/// </summary>
public sealed record ZoneLabel(Guid ZoneId, string Name, string? Count, string Level)
{
    /// <summary>The label for a zone's count, with "/capacity" when the zone has a capacity.</summary>
    public static ZoneLabel For(Guid zoneId, string name, int? count, int? capacity, ZoneLevel level) =>
        new(zoneId,
            name,
            count is int shown ? $"{shown}{(capacity is int max ? $"/{max}" : "")}" : null,
            level.ToString().ToLowerInvariant());
}
