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

// The Api needs a signed-in organizer (ID-19): the password comes from the environment, or is
// typed without being shown
string? password = Environment.GetEnvironmentVariable(SimulatorOptions.PasswordVariable);
if (string.IsNullOrEmpty(password))
{
    if (Console.IsInputRedirected)
    {
        Console.Error.WriteLine($"Set the organizer's password in the environment variable {SimulatorOptions.PasswordVariable}.");
        return 2;
    }
    password = ReadHidden($"Password for {options.Username}: ");
}
options = options with { Password = password };
Console.WriteLine("CrowdControl participant simulator");
Console.WriteLine($"  Api:            {options.Api}");
Console.WriteLine($"  Ingestion:      {options.Ingestion}");
Console.WriteLine($"  Participants:   {(options.Participants is int count ? $"{count} per event" : "auto (enough for every zone's capacity level)")}");
Console.WriteLine($"  Signed in as:   {options.Username}");
if (options.AllRunning)
{
    Console.WriteLine("  Events:         every running event (existing, not deleted)");
}
else if (options.EventId is { } eventId)
{
    Console.WriteLine($"  Event:          {eventId} (existing, not deleted)");
}
else
{
    Console.WriteLine($"  Festival:       new, {options.Duration:g} long, send interval {options.SendIntervalSeconds} s"
        + (options.Keep ? ", kept afterwards" : ", deleted afterwards"));
}
Console.WriteLine($"  Invalid share:  {options.BadShare.ToString("P0", CultureInfo.InvariantCulture)} of the valid ones");
Console.WriteLine($"  Phones:         {(options.Churn ? "come and go (1-7 % away at a time)" : "all share all the time (--no-churn)")}");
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

// Reads a line from the console without echoing it
static string ReadHidden(string prompt)
{
    Console.Write(prompt);
    System.Text.StringBuilder typed = new();
    while (true)
    {
        ConsoleKeyInfo key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return typed.ToString();
        }
        if (key.Key == ConsoleKey.Backspace)
        {
            if (typed.Length > 0)
            {
                typed.Length--;
            }
        }
        else if (!char.IsControl(key.KeyChar))
        {
            typed.Append(key.KeyChar);
        }
    }
}
