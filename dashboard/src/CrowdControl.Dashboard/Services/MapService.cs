using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Services;

// Draws the map (Leaflet via map.js) and renders every snapshot from the heatmap feed.
// Whether the feed is SignalR or a fake is decided in Program.cs.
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

    private async Task RenderAsync(HeatmapSnapshotDto snapshot)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("renderHeatmap", snapshot);
        }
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
            await _js.InvokeVoidAsync("selectZone", zoneId.ToString());
        }
    }

    /// <summary>
    /// Draws one snapshot, for a page that listens to the feed itself instead of
    /// <see cref="AddHeatmapFeed"/>, e.g. to draw only while its event is running.
    /// </summary>
    public Task RenderHeatmapAsync(HeatmapSnapshotDto snapshot)
    {
        return RenderAsync(snapshot);
    }

    /// <summary>Centres the map on a point at a zoom level (zoomTo in map.js), e.g. a searched town.</summary>
    public async Task ZoomToAsync(double latitude, double longitude, int zoom)
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("zoomTo", latitude, longitude, zoom);
        }
    }

    /// <summary>Removes the heatmap's dots, e.g. when the event has ended.</summary>
    public async Task ClearHeatmapAsync()
    {
        if (_mapInitialized)
        {
            await _js.InvokeVoidAsync("clearHeatmap");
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

    public async void AddHeatmapFeed()
    {
        _feed.SnapshotReceived += RenderAsync;
    }

    public async ValueTask DisposeAsync()
    {
        // Everything that belongs to this page is removed before the first await: Blazor disposes
        // the old page and then runs the new page's OnAfterRenderAsync without waiting for this
        // method, so anything done after an await would hit the new page's map and reference.
        _mapInitialized = false;
        _feed.SnapshotReceived -= RenderAsync;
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

/// <summary>A zone's label on the map: its text and "none", "ok", "warning" or "over" for the colour.</summary>
public sealed record ZoneLabel(Guid ZoneId, string Text, string Level);
