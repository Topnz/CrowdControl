using System.Globalization;
using CrowdControl.Simulator;
using CrowdControl.Simulator.Simulation;

// The participant simulator (mode 4): simulated phones that send positions through
// ingestion-server's POST /positions, so the whole pipeline is tested without the mobile app.

// The output is English, so times and numbers are written the same on every machine
// (a Danish machine would write 15.20.29 and 0,1)
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

ParseResult parsed = SimulatorOptions.Parse(args);
if (parsed.ShowHelp)
{
    Console.WriteLine(SimulatorOptions.Usage);
    return 0;
}
if (parsed.Error is not null)
{
    Console.Error.WriteLine(parsed.Error);
    Console.Error.WriteLine("Run with --help to see the options.");
    return 2;
}

SimulatorOptions options = parsed.Options!;
Console.WriteLine("CrowdControl participant simulator");
Console.WriteLine($"  Api:            {options.Api}");
Console.WriteLine($"  Ingestion:      {options.Ingestion}");
Console.WriteLine($"  Participants:   {options.Participants}");
if (options.EventId is { } eventId)
{
    Console.WriteLine($"  Event:          {eventId} (existing, not deleted)");
}
else
{
    Console.WriteLine($"  Festival:       new, {options.Duration:g} long, send interval {options.SendIntervalSeconds} s"
        + (options.Keep ? ", kept afterwards" : ", deleted afterwards"));
}
Console.WriteLine($"  Invalid share:  {options.BadShare.ToString("P0", CultureInfo.InvariantCulture)} of the valid ones");
Console.WriteLine();

// The first Ctrl+C stops the participants and still deletes the festival; a second one quits at once
using CancellationTokenSource stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    if (!stop.IsCancellationRequested)
    {
        e.Cancel = true;
        Console.WriteLine("Stopping … (press Ctrl+C again to quit without deleting the festival)");
        stop.Cancel();
    }
};

return await new FestivalRun(options, Console.Out).RunAsync(stop.Token);
