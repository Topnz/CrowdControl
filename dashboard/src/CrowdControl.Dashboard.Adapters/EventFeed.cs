using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using Microsoft.AspNetCore.SignalR.Client;

namespace CrowdControl.Dashboard.Adapters;

public class EventFeed : IEventFeed
{
    private readonly ApiAddress _api;
    private readonly HttpClient _httpClient;

    public EventFeed(ApiAddress api, HttpClient httpClient)
    {
        _api = api;
        _httpClient = httpClient;
    }

    public async void CreateEvent(CreateEventRequestDto createEventRequestDto, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Got new event");
        var response = await _httpClient.PostAsJsonAsync(
            _api.Resolve("/events"),
            createEventRequestDto,
            cancellationToken
        );
        
        Console.WriteLine(response.Content.ReadAsStringAsync().Result);
    }
    public async void EditEvent(EditEventRequestDto editEventRequestDto, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Editing event");
        var response = await _httpClient.PutAsJsonAsync(
            _api.Resolve($"/events/{editEventRequestDto.Id}"),
            editEventRequestDto,
            cancellationToken
        );
    }

    public async Task<EventDto?> GetEvent(Guid id, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Getting event");

        var response = await _httpClient.GetFromJsonAsync<EventDto>(
            _api.Resolve($"/events/{id}"),
            cancellationToken
        );

        return response;
    }
}
