using CrowdControl.Dashboard.Core.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// Keeps ?feed=… in the address bar after every navigation on the pages whose data depends on it
/// (an event, its history, creating or editing one: <see cref="DataModes.BelongsInAddress"/>), so
/// such an address shows the <see cref="DataMode"/> and can be copied as it is; on the other pages
/// it is removed. The mode itself is remembered in the browser either way. Only the address bar
/// changes (history.replaceState in wwwroot/js/address.js): the page is not loaded again. Started
/// once in Program.cs and lives as long as the page.
/// </summary>
public sealed class DataModeAddress(NavigationManager navigation, IJSRuntime js, CurrentDataMode current)
{
    /// <summary>Starts keeping the address bar in step after every navigation.</summary>
    public async Task StartAsync()
    {
        navigation.LocationChanged += OnLocationChanged;
        await ShowModeAsync(navigation.Uri);
    }

    private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        // async void: an event handler; a failure only leaves the address without ?feed
        try
        {
            await ShowModeAsync(e.Location);
        }
        catch (JSException)
        {
        }
    }

    private async Task ShowModeAsync(string address)
    {
        string shown = DataModes.AddressFor(address, navigation.ToBaseRelativePath(address), current.Mode);
        if (shown != address)
        {
            await js.InvokeVoidAsync("ccReplaceAddress", shown);
        }
    }
}
