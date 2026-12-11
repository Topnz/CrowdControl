using System.Diagnostics;
using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// One run of the simulator: waits for the Api, creates the festival (or reads --event, or every
/// running event with --all-running), waits until ingestion knows them, lets each event's
/// participants send until its end time or Ctrl+C, and then deletes the festival again. Every step
/// prints what it found, so a failing part of the pipeline is easy to spot.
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
        List<EventDto> events;
        try
        {
            await WaitUntilUpAsync("the Api", options.Api, client.ApiIsUpAsync, "Api – lokal or LAN", stop);
            await client.SignInAsync(options.Username, options.Password, stop);
            output.WriteLine($"Signed in to the Api as {options.Username}.");
            // Before the festival is created, so the 30 s for ingestion to know it measures ID-23
            await WaitUntilUpAsync("ingestion", options.Ingestion, client.IngestionIsUpAsync, "Ingestion – lokal or LAN", stop);
            if (options.AllRunning)
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                events = (await client.GetEventsAsync(stop))
                    .Where(candidate => candidate.StartTime <= now && candidate.EndTime > now)
                    .ToList();
                if (events.Count == 0)
                {
                    throw new SimulatorException("No event is running now. Create one in the dashboard, or leave out --all-running to let the simulator create a festival.");
                }
                output.WriteLine($"Using the {events.Count} running events: {string.Join(", ", events.Select(running => $"\"{running.Name}\""))}.");
            }
            else if (options.EventId is { } eventId)
            {
                EventDto existing = await client.GetEventAsync(eventId, stop)
                    ?? throw new SimulatorException($"The Api does not know the event {eventId}.");
                output.WriteLine($"Using the event \"{existing.Name}\" with {existing.Zones.Count} zones.");
                events = [existing];
            }
            else
            {
                festival = await CreateFestivalAsync(client, stop);
                created = true;
                events = [festival];
            }

            // A festival the simulator creates keeps its 200 phones unless told otherwise; its
            // capacities follow that number (Festival.CapacityFor)
            List<CrowdPlan> plans = events
                .Select(simulated => CrowdPlan.For(simulated,
                    created ? options.Participants ?? SimulatorOptions.FestivalParticipants : options.Participants,
                    churn: options.Churn))
                .ToList();
            int total = plans.Sum(plan => plan.Participants);
            if (total > SimulatorOptions.MaxParticipants)
            {
                throw new SimulatorException($"The events need {total} participants in all, more than {SimulatorOptions.MaxParticipants}. Give fewer with --participants; every zone is then lowered alike.");
            }

            EventInfoDto[] infos = await Task.WhenAll(events.Select(simulated => WaitForIngestionAsync(client, simulated, stop)));
            // 3: the pipeline ran, but some answers were not the expected ones
            return await SendUntilEndAsync(client, plans, infos, stop) ? 0 : 3;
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
            int? capacity = Festival.CapacityFor(capacityShare, options.Participants ?? SimulatorOptions.FestivalParticipants);
            zones.Add(await client.CreateZoneAsync(festival.EventId, new CreateZoneRequestDto(name, area, capacity), stop));
        }
        output.WriteLine($"Created \"{festival.Name}\" ({festival.EventId}) with {zones.Count} stages as zones.");
        return festival with { Zones = zones };
    }

    // The mobile app asks ingestion for the event before it shares; a 200 also shows that
    // event.created reached ingestion over RabbitMQ (ID-23)
    private async Task<EventInfoDto> WaitForIngestionAsync(CrowdControlClient client, EventDto simulated, CancellationToken stop)
    {
        Guid eventId = simulated.EventId;
        Stopwatch waited = Stopwatch.StartNew();
        string? lastProblem = null;
        while (waited.Elapsed < IngestionWait)
        {
            try
            {
                EventInfoDto? info = await client.GetEventInfoAsync(eventId, stop);
                if (info is not null)
                {
                    output.WriteLine($"Ingestion knew \"{simulated.Name}\" after {waited.Elapsed.TotalSeconds:0.0} s; send interval {info.SendIntervalSeconds} s, ends {IngestionTime.Parse(info.EndTime).ToLocalTime():yyyy-MM-dd HH:mm:ss}.");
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
            $"Ingestion at {options.Ingestion} did not know \"{simulated.Name}\" within {IngestionWait.TotalSeconds:0} s: {lastProblem}. "
            + "Ingestion must run in lokal or LAN (not offline), and RabbitMQ must be up so event.created reaches it.");
    }

    /// <summary>Returns true when every position got the answer its kind should get.</summary>
    private async Task<bool> SendUntilEndAsync(CrowdControlClient client, IReadOnlyList<CrowdPlan> plans,
        IReadOnlyList<EventInfoDto> infos, CancellationToken stop)
    {
        Random seeds = new Random();
        // The plans' swings are measured from here, for every event alike
        Stopwatch elapsed = Stopwatch.StartNew();
        List<Task> sending = [];
        List<CancellationTokenSource> running = [];
        List<Participant> everyone = [];
        for (int i = 0; i < plans.Count; i++)
        {
            CrowdPlan plan = plans[i];
            TimeSpan interval = TimeSpan.FromSeconds(infos[i].SendIntervalSeconds);
            DateTimeOffset start = IngestionTime.Parse(infos[i].StartTime);
            DateTimeOffset end = IngestionTime.Parse(infos[i].EndTime);
            // Sharing stops at the event's end time, as in the mobile app (ID-21)
            TimeSpan untilEnd = end - DateTimeOffset.UtcNow;
            if (untilEnd <= TimeSpan.Zero)
            {
                throw new SimulatorException($"\"{plan.Event.Name}\" ended at {end.ToLocalTime():yyyy-MM-dd HH:mm:ss}.");
            }
            CancellationTokenSource untilItEnds = CancellationTokenSource.CreateLinkedTokenSource(stop);
            untilItEnds.CancelAfter(untilEnd);
            running.Add(untilItEnds);

            List<Participant> participants = plan.CreateParticipants(seeds, elapsed.Elapsed);
            everyone.AddRange(participants);
            Describe(plan, interval, end);
            // Start times are spread over one interval, so the load is even and not one burst.
            // Shuffled, so a zone's participants do not all start together.
            Participant[] spread = participants.OrderBy(_ => seeds.Next()).ToArray();
            sending.AddRange(spread.Select((participant, index) => SendAsync(client, plan.Event, start, participant, interval,
                SendSchedule.StartDelay(index, spread.Length, interval), elapsed, untilItEnds.Token)));
        }

        output.WriteLine($"{plans.Sum(plan => plan.Participants)} participants in all. Press Ctrl+C to stop.");
        using CancellationTokenSource statusStop = CancellationTokenSource.CreateLinkedTokenSource(stop);
        Task status = PrintStatusAsync(elapsed, () => everyone.Count(participant => !participant.IsAway), everyone.Count, statusStop.Token);

        await Task.WhenAll(sending);
        statusStop.Cancel();
        await status;
        running.ForEach(source => source.Dispose());
        output.WriteLine(stop.IsCancellationRequested ? "Stopped." : "The events have ended; sharing stopped (ID-21).");
        output.WriteLine($"Total after {elapsed.Elapsed:hh\\:mm\\:ss}: {_statistics.Summary()}");
        long wrong = _statistics.Unexpected - _statistics.Unreachable;
        output.WriteLine(wrong == 0
            ? "Every answer was the expected one."
            : $"{wrong} answers were not the expected one; see the kinds above whose two numbers differ.");
        return wrong == 0 && _statistics.Unreachable == 0;
    }

    // One line per event, and how its zones' levels are spread, e.g. "12 under 90 %, 6 around 90 %, …"
    private void Describe(CrowdPlan plan, TimeSpan interval, DateTimeOffset end)
    {
        output.WriteLine($"\"{plan.Event.Name}\": {plan.Participants} participants every {interval.TotalSeconds:0} s until {end.ToLocalTime():yyyy-MM-dd HH:mm:ss}"
            + $" ({plan.Homed} in {plan.Zones.Count} zones with a capacity, {plan.Roamers} walking around).");
        if (plan.Zones.Count > 0)
        {
            int under = plan.Zones.Count(zone => zone.Level < 0.9);
            int warning = plan.Zones.Count(zone => zone.Level is >= 0.9 and < 1.0);
            int full = plan.Zones.Count(zone => zone.Level is >= 1.0 and < 1.1);
            int over = plan.Zones.Count(zone => zone.Level >= 1.1);
            output.WriteLine($"  Zone levels: {under} under 90 %, {warning} around 90 %, {full} around 100 %, {over} around 110 %."
                + " A zone inside another one also counts there, so the outer one can end higher.");
        }
        if (plan.Churn is not null)
        {
            output.WriteLine($"  Phones come and go: {Churn.MeanAway - Churn.Swing:P0}-{Churn.MaxAway:P0} of them are away at a time, back after 2-10 minutes with a new session"
                + " (--no-churn to keep them all sharing).");
        }
        if (plan.ScaledDown)
        {
            output.WriteLine($"  Too few participants for the levels: every zone is lowered to {plan.Zones[0].Scale:P0} of its level.");
        }
    }

    private async Task SendAsync(CrowdControlClient client, EventDto simulated, DateTimeOffset start, Participant participant,
        TimeSpan interval, TimeSpan startDelay, Stopwatch elapsed, CancellationToken ct)
    {
        try
        {
            await Task.Delay(startDelay, ct);
            while (!ct.IsCancellationRequested)
            {
                // Measured from the start of the send (SendSchedule)
                long started = Stopwatch.GetTimestamp();
                participant.Move(interval, elapsed.Elapsed);
                if (!participant.Shares(elapsed.Elapsed, interval))
                {
                    // Away (Churn) or a missed send; it keeps walking and tries again next interval
                    await Task.Delay(interval, ct);
                    continue;
                }
                PositionRequestDto report = participant.Report(simulated.EventId, DateTimeOffset.UtcNow);
                _statistics.Record(null, await client.SendPositionAsync(report, ct));
                // Now and then an invalid position as well, right after the valid one, so
                // "repeated" comes within the rate limit's window (--bad-share)
                if (Random.Shared.NextDouble() < options.BadShare)
                {
                    InvalidKind kind = InvalidPositions.Kinds[Random.Shared.Next(InvalidPositions.Kinds.Count)];
                    PositionRequestDto invalid = InvalidPositions.Build(kind, report, start, simulated.Area);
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

    private async Task PrintStatusAsync(Stopwatch elapsed, Func<int> sharing, int phones, CancellationToken ct)
    {
        using PeriodicTimer timer = new PeriodicTimer(StatusInterval);
        try
        {
            long before = 0;
            while (await timer.WaitForNextTickAsync(ct))
            {
                long sent = _statistics.Sent;
                double perSecond = (sent - before) / StatusInterval.TotalSeconds;
                before = sent;
                output.WriteLine($"[{elapsed.Elapsed:hh\\:mm\\:ss}] {sharing()} of {phones} phones sharing | {perSecond:0} positions/s | {_statistics.Summary()}");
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
