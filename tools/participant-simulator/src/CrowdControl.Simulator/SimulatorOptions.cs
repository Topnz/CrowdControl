using System.Globalization;

namespace CrowdControl.Simulator;

/// <summary>
/// The simulator's settings, from the command line. Every option has a default, so
/// <c>dotnet run</c> without options simulates 200 participants at a new festival on this machine.
/// </summary>
public record SimulatorOptions
{
    /// <summary>The Api's address (--api).</summary>
    public Uri Api { get; init; } = new Uri("http://localhost:5262");
    /// <summary>Ingestion-server's address (--ingestion).</summary>
    public Uri Ingestion { get; init; } = new Uri("http://localhost:8080");
    /// <summary>
    /// How many phones send positions per event (--participants), or null for "auto": enough for
    /// every zone's capacity profile (CrowdPlan), and <see cref="FestivalParticipants"/> for a
    /// festival the simulator creates.
    /// </summary>
    public int? Participants { get; init; }
    /// <summary>
    /// How long the festival the simulator creates lasts; the simulator stops at its end (ID-21).
    /// </summary>
    public TimeSpan Duration { get; init; } = TimeSpan.FromHours(2);
    /// <summary>
    /// The festival's send interval in seconds. With --event the event's own interval is used.
    /// </summary>
    public int SendIntervalSeconds { get; init; } = 10;
    /// <summary>
    /// The chance that a valid send is followed by a deliberately invalid position, so ingestion's and
    /// the Api's checks are hit (outside the area, repeated at once, inaccurate, before the start).
    /// </summary>
    public double BadShare { get; init; } = 0.05;
    /// <summary>
    /// An existing event to send to instead of creating a festival; it is never deleted (--event).
    /// </summary>
    public Guid? EventId { get; init; }
    /// <summary>Simulate every event that is running when the simulator starts (--all-running).</summary>
    public bool AllRunning { get; init; }
    /// <summary>
    /// Phones come and go (Churn), so the totals swing as at a real event; --no-churn keeps every
    /// phone sharing, so the event's total is exactly the number of phones.
    /// </summary>
    public bool Churn { get; init; } = true;
    /// <summary>Keep the created festival when the simulator stops (--keep).</summary>
    public bool Keep { get; init; }
    /// <summary>The organizer account the simulator signs in with (--username, ID-19).</summary>
    public string Username { get; init; } = "organizer";
    /// <summary>
    /// The organizer's password. Never an option, so it does not end up in the shell's history:
    /// Program.cs reads it from PasswordVariable or asks for it.
    /// </summary>
    public string Password { get; init; } = "";

    /// <summary>The environment variable with the organizer's password.</summary>
    public const string PasswordVariable = "CROWDCONTROL_PASSWORD";

    /// <summary>The most phones in one run, all events together.</summary>
    public const int MaxParticipants = 300_000;

    /// <summary>The phones at a festival the simulator creates when --participants is not given.</summary>
    public const int FestivalParticipants = 200;

    public const string Usage = """
        CrowdControl participant simulator: simulated phones that send positions through
        ingestion-server (POST /positions) like the mobile app, so the whole pipeline is tested:
        ingestion's checks, RabbitMQ, processing-server's counting and filtering, history, dashboard.
        By default it creates a festival with stages as zones, and deletes it again when it stops.
        Each zone with a capacity gets participants for a level from its ID, the same as the
        dashboard's ?feed=sim: around 40-78 %, 90 %, 100 % or 110 % of its capacity, swinging.

        Usage: dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator -- [options]

        Options:
          --api <url>              processing-server (default http://localhost:5262)
          --ingestion <url>        ingestion-server (default http://localhost:8080)
                                   From another PC: the addresses the host's Api prints in LAN mode.
          --participants <n|auto>  simulated phones per event, 1-300000 in all (default auto:
                                   enough for every zone's capacity level plus 20 % walking
                                   around; 200 at a festival the simulator creates)
          --duration <time>        the festival's length, e.g. 30m or 2h (default 2h)
          --send-interval <time>   the festival's send interval, e.g. 10s or 1m (default 10s)
          --bad-share <share>      invalid positions per valid one, 0-1 or a percentage (default 0.05):
                                   outside the area, repeated at once, 80 m accuracy, before the start
          --event <id>             send to an existing event instead; it is not deleted
          --all-running            send to every event running now (e.g. the demo data's three),
                                   each at its own send interval until it ends; none is deleted
          --no-churn               every phone shares all the time, so the event's total is exactly
                                   the number of phones (default: 1-7 % are away at a time and
                                   come back after 2-10 minutes with a new session, as in the app)
          --keep                   keep the created festival when the simulator stops
          --username <name>        the organizer account to sign in with (default organizer)
          --help                   show this text

        The Api needs a signed-in organizer (ID-19). The password is read from the environment
        variable CROWDCONTROL_PASSWORD, or asked for when the simulator starts.
        """;

    /// <summary>
    /// Reads the command line. Accepts "--name value" and "--name=value".
    /// </summary>
    public static ParseResult Parse(IReadOnlyList<string> args)
    {
        SimulatorOptions options = new SimulatorOptions();
        HashSet<string> given = [];

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            if (arg is "--help" or "-h" or "-?")
            {
                return ParseResult.Help();
            }
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                return ParseResult.Fail($"Unexpected argument \"{arg}\".");
            }

            string name = arg;
            string? value = null;
            int equals = arg.IndexOf('=');
            if (equals > 0)
            {
                name = arg[..equals];
                value = arg[(equals + 1)..];
            }
            if (!given.Add(name))
            {
                return ParseResult.Fail($"{name} is given twice.");
            }

            if (name is "--keep" or "--all-running" or "--no-churn")
            {
                if (value is not null)
                {
                    return ParseResult.Fail($"{name} takes no value.");
                }
                options = name switch
                {
                    "--keep" => options with { Keep = true },
                    "--all-running" => options with { AllRunning = true },
                    _ => options with { Churn = false }
                };
                continue;
            }

            if (value is null)
            {
                if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    return ParseResult.Fail($"{name} needs a value.");
                }
                value = args[++i];
            }

            string? error;
            (options, error) = name switch
            {
                "--api" => ParseUrl(value, name, options, (current, url) => current with { Api = url }),
                "--ingestion" => ParseUrl(value, name, options, (current, url) => current with { Ingestion = url }),
                "--participants" => ParseParticipants(value, options),
                "--duration" => ParseDuration(value, options),
                "--send-interval" => ParseSendInterval(value, options),
                "--bad-share" => ParseBadShare(value, options),
                "--username" => string.IsNullOrWhiteSpace(value)
                    ? (options, "--username needs a name.")
                    : (options with { Username = value.Trim() }, null),
                "--event" => Guid.TryParse(value, out Guid eventId)
                    ? (options with { EventId = eventId }, null)
                    : (options, $"--event must be an event ID (a UUID), not \"{value}\"."),
                _ => (options, $"Unknown option {name}."),
            };
            if (error is not null)
            {
                return ParseResult.Fail(error);
            }
        }

        if (options.EventId is not null && options.AllRunning)
        {
            return ParseResult.Fail("--event and --all-running cannot be used together.");
        }
        // An existing event has its own length and interval, and the simulator never deletes it
        if (options.EventId is not null || options.AllRunning)
        {
            string[] onlyForFestival = ["--duration", "--send-interval", "--keep"];
            string? conflict = onlyForFestival.FirstOrDefault(given.Contains);
            if (conflict is not null)
            {
                string other = options.AllRunning ? "--all-running" : "--event";
                return ParseResult.Fail($"{conflict} only applies to a festival the simulator creates, not with {other}.");
            }
        }

        return ParseResult.Ok(options);
    }

    private static (SimulatorOptions, string?) ParseUrl(string value, string name, SimulatorOptions options,
        Func<SimulatorOptions, Uri, SimulatorOptions> apply)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out Uri? url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps))
        {
            return (apply(options, url), null);
        }
        return (options, $"{name} must be an http:// or https:// address, not \"{value}\".");
    }

    private static (SimulatorOptions, string?) ParseParticipants(string value, SimulatorOptions options)
    {
        if (value.Trim().Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return (options with { Participants = null }, null);
        }
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int participants)
            && participants >= 1 && participants <= MaxParticipants)
        {
            return (options with { Participants = participants }, null);
        }
        return (options, $"--participants must be auto or a whole number from 1 to {MaxParticipants}, not \"{value}\".");
    }

    private static (SimulatorOptions, string?) ParseDuration(string value, SimulatorOptions options)
    {
        TimeSpan? duration = ParseTime(value);
        if (duration is null || duration < TimeSpan.FromMinutes(1))
        {
            return (options, $"--duration must be at least 1 minute, e.g. 30m or 2h, not \"{value}\".");
        }
        return (options with { Duration = duration.Value }, null);
    }

    private static (SimulatorOptions, string?) ParseSendInterval(string value, SimulatorOptions options)
    {
        TimeSpan? interval = ParseTime(value);
        // Whole seconds of at least 1, like sendIntervalSeconds in the contract
        if (interval is null || interval < TimeSpan.FromSeconds(1) || interval.Value.Ticks % TimeSpan.TicksPerSecond != 0)
        {
            return (options, $"--send-interval must be whole seconds of at least 1, e.g. 10s or 1m, not \"{value}\".");
        }
        return (options with { SendIntervalSeconds = (int)interval.Value.TotalSeconds }, null);
    }

    private static (SimulatorOptions, string?) ParseBadShare(string value, SimulatorOptions options)
    {
        // Danish machines write 0,05; a percentage such as 5% is accepted too
        string text = value.Trim().Replace(',', '.');
        bool percent = text.EndsWith('%');
        if (percent)
        {
            text = text[..^1];
        }
        if (double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double share))
        {
            if (percent)
            {
                share /= 100;
            }
            if (share >= 0 && share <= 1)
            {
                return (options with { BadShare = share }, null);
            }
        }
        return (options, $"--bad-share must be from 0 to 1 (e.g. 0.05) or a percentage (e.g. 5%), not \"{value}\".");
    }

    /// <summary>
    /// A time as a number with s, m or h, e.g. 90s, 30m or 2h. A bare number means seconds.
    /// </summary>
    public static TimeSpan? ParseTime(string value)
    {
        string text = value.Trim().ToLowerInvariant();
        Func<double, TimeSpan> unit = TimeSpan.FromSeconds;
        if (text.EndsWith('h'))
        {
            unit = TimeSpan.FromHours;
            text = text[..^1];
        }
        else if (text.EndsWith('m'))
        {
            unit = TimeSpan.FromMinutes;
            text = text[..^1];
        }
        else if (text.EndsWith('s'))
        {
            text = text[..^1];
        }

        if (double.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double amount)
            && amount > 0 && amount <= 24 * 365)
        {
            return unit(amount);
        }
        return null;
    }
}

/// <summary>
/// What <see cref="SimulatorOptions.Parse"/> found: the options, a request for help, or an error.
/// </summary>
public record ParseResult(SimulatorOptions? Options, bool ShowHelp, string? Error)
{
    /// <summary>Parsed options to run with.</summary>
    public static ParseResult Ok(SimulatorOptions options) => new ParseResult(options, false, null);
    /// <summary>The user asked for --help.</summary>
    public static ParseResult Help() => new ParseResult(null, true, null);
    /// <summary>The command line could not be read; the error says why.</summary>
    public static ParseResult Fail(string error) => new ParseResult(null, false, error);
}
