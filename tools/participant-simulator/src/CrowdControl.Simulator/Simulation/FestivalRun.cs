using System.Diagnostics;
using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// One run of the simulator: waits for the Api, creates the festival (or reads --event), waits
/// until ingestion knows it, lets the participants send until the end time or Ctrl+C, and then
/// deletes the festival again. Every step prints what it found, so a failing part of the pipeline
/// is easy to spot.
/// </summary>
public class FestivalRun(SimulatorOptions options, TextWriter output)
{
    // Long enough for ingestion's Maven build when everything is started together (VS Code's
    // "Alt – simuleret festival")
    private static readonly TimeSpan StartupWait = TimeSpan.FromMinutes(3);
    // ID-23 asks for 30 s from creating an event until ingestion receives positions for it
    private static readonly TimeSpan IngestionWait = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan StatusInterval = TimeSpan.FromSeconds(10);

    private readonly SendStatistics _statistics = new SendStatistics();

    /// <summary>Runs until the event ends or <paramref name="stop"/> is cancelled. Returns the exit code.</summary>
    public async Task<int> RunAsync(CancellationToken stop)
    {
        using CrowdControlClient client = new CrowdControlClient(options.Api, options.Ingestion);
        EventDto? festival = null;
        bool created = false;
        try
        {
            await WaitUntilUpAsync("the Api", options.Api, client.ApiIsUpAsync, "Api – lokal or LAN", stop);
            await client.SignInAsync(options.Username, options.Password, stop);
            output.WriteLine($"Signed in to the Api as {options.Username}.");
            // Before the festival is created, so the 30 s for ingestion to know it measures ID-23
            await WaitUntilUpAsync("ingestion", options.Ingestion, client.IngestionIsUpAsync, "Ingestion – lokal or LAN", stop);
            if (options.EventId is { } eventId)
            {
                festival = await client.GetEventAsync(eventId, stop)
                    ?? throw new SimulatorException($"The Api does not know the event {eventId}.");
                output.WriteLine($"Using the event \"{festival.Name}\" with {festival.Zones.Count} zones.");
            }
            else
            {
                festival = await CreateFestivalAsync(client, stop);
                created = true;
            }

            EventInfoDto info = await WaitForIngestionAsync(client, festival.EventId, stop);
            // 3: the pipeline ran, but some answers were not the expected ones
            return await SendUntilEndAsync(client, festival, info, stop) ? 0 : 3;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            output.WriteLine("Stopped before the participants started.");
            return 0;
        }
        catch (SimulatorException exception)
        {
            output.WriteLine($"Error: {exception.Message}");
            return 1;
        }
        finally
        {
            if (created && festival is not null)
            {
                await CleanUpAsync(client, festival);
            }
        }
    }

    private async Task WaitUntilUpAsync(string what, Uri address, Func<CancellationToken, Task<bool>> isUp,
        string configuration, CancellationToken stop)
    {
        Stopwatch waited = Stopwatch.StartNew();
        bool told = false;
        while (!await isUp(stop))
        {
            if (waited.Elapsed > StartupWait)
            {
                throw new SimulatorException($"{char.ToUpper(what[0])}{what[1..]} at {address} did not answer within {StartupWait.TotalMinutes:0} minutes. Is it running ({configuration})?");
            }
            if (!told)
            {
                output.WriteLine($"Waiting for {what} at {address} …");
                told = true;
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stop);
        }
    }

    private async Task<EventDto> CreateFestivalAsync(CrowdControlClient client, CancellationToken stop)
    {
        // Started a minute ago, so it is running at once; whole seconds keep the name readable
        DateTimeOffset now = DateTimeOffset.UtcNow;
        DateTimeOffset start = new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero).AddMinutes(-1);
        CreateEventRequestDto request = new CreateEventRequestDto(
            Festival.NameAt(start), start, start + TimeSpan.FromMinutes(1) + options.Duration,
            options.SendIntervalSeconds, Festival.Area);
        EventDto festival = await client.CreateEventAsync(request, stop);

        List<ZoneDto> zones = [];
        foreach ((string name, IReadOnlyList<GeoPointDto> area, double? capacityShare) in Festival.Stages)
        {
            int? capacity = Festival.CapacityFor(capacityShare, options.Participants);
            zones.Add(await client.CreateZoneAsync(festival.EventId, new CreateZoneRequestDto(name, area, capacity), stop));
        }
        output.WriteLine($"Created \"{festival.Name}\" ({festival.EventId}) with {zones.Count} stages as zones.");
        return festival with { Zones = zones };
    }

    // The mobile app asks ingestion for the event before it shares; a 200 also shows that
    // event.created reached ingestion over RabbitMQ (ID-23)
    private async Task<EventInfoDto> WaitForIngestionAsync(CrowdControlClient client, Guid eventId, CancellationToken stop)
    {
        Stopwatch waited = Stopwatch.StartNew();
        string? lastProblem = null;
        while (waited.Elapsed < IngestionWait)
        {
            try
            {
                EventInfoDto? info = await client.GetEventInfoAsync(eventId, stop);
                if (info is not null)
                {
                    output.WriteLine($"Ingestion knew the event after {waited.Elapsed.TotalSeconds:0.0} s; send interval {info.SendIntervalSeconds} s, ends {IngestionTime.Parse(info.EndTime).ToLocalTime():HH:mm:ss}.");
                    return info;
                }
                lastProblem = "it answers 404 (it does not know the event yet)";
            }
            catch (HttpRequestException exception)
            {
                lastProblem = $"it cannot be reached ({exception.Message})";
            }
            catch (TaskCanceledException) when (!stop.IsCancellationRequested)
            {
                lastProblem = "it did not answer in time";
            }
            await Task.Delay(TimeSpan.FromMilliseconds(250), stop);
        }
        throw new SimulatorException(
            $"Ingestion at {options.Ingestion} did not know the event within {IngestionWait.TotalSeconds:0} s: {lastProblem}. "
            + "Ingestion must run in lokal or LAN (not offline), and RabbitMQ must be up so event.created reaches it.");
    }

    /// <summary>Returns true when every position got the answer its kind should get.</summary>
    private async Task<bool> SendUntilEndAsync(CrowdControlClient client, EventDto festival, EventInfoDto info, CancellationToken stop)
    {
        TimeSpan interval = TimeSpan.FromSeconds(info.SendIntervalSeconds);
        DateTimeOffset start = IngestionTime.Parse(info.StartTime);
        DateTimeOffset end = IngestionTime.Parse(info.EndTime);
        using CancellationTokenSource running = CancellationTokenSource.CreateLinkedTokenSource(stop);
        // Sharing stops at the event's end time, as in the mobile app (ID-21)
        TimeSpan untilEnd = end - DateTimeOffset.UtcNow;
        if (untilEnd <= TimeSpan.Zero)
        {
            throw new SimulatorException($"The event ended at {end.ToLocalTime():yyyy-MM-dd HH:mm:ss}.");
        }
        running.CancelAfter(untilEnd);

        IReadOnlyList<IReadOnlyList<GeoPointDto>> stages = festival.Zones.Select(zone => zone.Area).ToList();
        Random seeds = new Random();
        List<Participant> participants = Enumerable.Range(0, options.Participants)
            .Select(_ => new Participant(festival.Area, stages, new Random(seeds.Next())))
            .ToList();

        output.WriteLine($"{participants.Count} participants send every {interval.TotalSeconds:0} s until {end.ToLocalTime():HH:mm:ss}. Press Ctrl+C to stop.");
        Stopwatch elapsed = Stopwatch.StartNew();
        // Start times are spread over one interval, so the load is even and not one burst
        List<Task> sending = participants
            .Select((participant, index) => SendAsync(client, festival, start, participant, interval,
                SendSchedule.StartDelay(index, participants.Count, interval), running.Token))
            .ToList();
        Task status = PrintStatusAsync(elapsed, running.Token);

        await Task.WhenAll(sending);
        await status;
        output.WriteLine(stop.IsCancellationRequested ? "Stopped." : "The event has ended; sharing stopped (ID-21).");
        output.WriteLine($"Total after {elapsed.Elapsed:hh\\:mm\\:ss}: {_statistics.Summary()}");
        long wrong = _statistics.Unexpected - _statistics.Unreachable;
        output.WriteLine(wrong == 0
            ? "Every answer was the expected one."
            : $"{wrong} answers were not the expected one; see the kinds above whose two numbers differ.");
        return wrong == 0 && _statistics.Unreachable == 0;
    }

    private async Task SendAsync(CrowdControlClient client, EventDto festival, DateTimeOffset start, Participant participant,
        TimeSpan interval, TimeSpan startDelay, CancellationToken ct)
    {
        try
        {
            await Task.Delay(startDelay, ct);
            while (!ct.IsCancellationRequested)
            {
                // Measured from the start of the send (SendSchedule)
                long started = Stopwatch.GetTimestamp();
                participant.Move(interval);
                PositionRequestDto report = participant.Report(festival.EventId, DateTimeOffset.UtcNow);
                _statistics.Record(null, await client.SendPositionAsync(report, ct));
                // Now and then an invalid position as well, right after the valid one, so
                // "repeated" comes within the rate limit's window (--bad-share)
                if (Random.Shared.NextDouble() < options.BadShare)
                {
                    InvalidKind kind = InvalidPositions.Kinds[Random.Shared.Next(InvalidPositions.Kinds.Count)];
                    PositionRequestDto invalid = InvalidPositions.Build(kind, report, start, festival.Area);
                    _statistics.Record(kind, await client.SendPositionAsync(invalid, ct));
                }
                TimeSpan wait = SendSchedule.WaitAfter(interval, Stopwatch.GetElapsedTime(started));
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, ct);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Stopped (end time or Ctrl+C)
        }
    }

    private async Task PrintStatusAsync(Stopwatch elapsed, CancellationToken ct)
    {
        using PeriodicTimer timer = new PeriodicTimer(StatusInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                output.WriteLine($"[{elapsed.Elapsed:hh\\:mm\\:ss}] {_statistics.Summary()}");
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped together with the participants
        }
    }

    // Deletes the festival (ID-35) and waits until ingestion no longer knows it, which shows that
    // event.deleted reached it. Runs also after Ctrl+C, with its own time limit.
    private async Task CleanUpAsync(CrowdControlClient client, EventDto festival)
    {
        if (options.Keep)
        {
            output.WriteLine($"Kept \"{festival.Name}\" ({festival.EventId}); delete it in the dashboard when done.");
            return;
        }

        using CancellationTokenSource limit = new CancellationTokenSource(IngestionWait);
        try
        {
            bool deleted = await client.DeleteEventAsync(festival.EventId, limit.Token);
            output.WriteLine(deleted ? $"Deleted \"{festival.Name}\"." : $"\"{festival.Name}\" was already deleted.");

            Stopwatch waited = Stopwatch.StartNew();
            while (await client.GetEventInfoAsync(festival.EventId, limit.Token) is not null)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250), limit.Token);
            }
            output.WriteLine($"Ingestion stopped knowing the event after {waited.Elapsed.TotalSeconds:0.0} s (event.deleted).");
        }
        catch (Exception exception) when (exception is SimulatorException or HttpRequestException or OperationCanceledException)
        {
            output.WriteLine($"Could not finish deleting \"{festival.Name}\" ({festival.EventId}): {exception.Message}. Delete it in the dashboard.");
        }
    }
}
