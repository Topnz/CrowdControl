namespace CrowdControl.Simulator.Tests;

/// <summary>
/// The command line: defaults, every option in both forms, and clear errors.
/// </summary>
public class SimulatorOptionsTests
{
    [Fact]
    public void Parse_NoArguments_GivesTheDefaults()
    {
        SimulatorOptions options = Parsed();

        Assert.Equal(new Uri("http://localhost:5262"), options.Api);
        Assert.Equal(new Uri("http://localhost:8080"), options.Ingestion);
        Assert.Null(options.Participants);
        Assert.False(options.AllRunning);
        Assert.True(options.Churn);
        Assert.Equal(TimeSpan.FromHours(2), options.Duration);
        Assert.Equal(10, options.SendIntervalSeconds);
        Assert.Equal(0.05, options.BadShare);
        Assert.Null(options.EventId);
        Assert.False(options.Keep);
    }

    [Fact]
    public void Parse_EveryOption_IsRead()
    {
        SimulatorOptions options = Parsed(
            "--api", "http://192.168.1.20:5262",
            "--ingestion=http://192.168.1.20:8080",
            "--participants", "500",
            "--duration", "30m",
            "--send-interval", "1m",
            "--bad-share", "0.1",
            "--keep");

        Assert.Equal(new Uri("http://192.168.1.20:5262"), options.Api);
        Assert.Equal(new Uri("http://192.168.1.20:8080"), options.Ingestion);
        Assert.Equal(500, options.Participants);
        Assert.Equal(TimeSpan.FromMinutes(30), options.Duration);
        Assert.Equal(60, options.SendIntervalSeconds);
        Assert.Equal(0.1, options.BadShare, 10);
        Assert.True(options.Keep);
    }

    [Fact]
    public void Parse_ExistingEvent_IsRead()
    {
        Guid eventId = Guid.NewGuid();

        Assert.Equal(eventId, Parsed("--event", eventId.ToString()).EventId);
    }

    [Theory]
    [InlineData("5%", 0.05)]
    [InlineData("0,25", 0.25)]
    [InlineData("0", 0.0)]
    [InlineData("1", 1.0)]
    public void Parse_BadShare_AcceptsPercentagesAndCommas(string value, double expected)
    {
        Assert.Equal(expected, Parsed("--bad-share", value).BadShare, 10);
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("90s", 90)]
    [InlineData("1,5m", 90)]
    [InlineData("2h", 7200)]
    public void ParseTime_SecondsMinutesAndHours(string value, double seconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(seconds), SimulatorOptions.ParseTime(value));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Parse_Help_AsksForTheUsage(string arg)
    {
        Assert.True(SimulatorOptions.Parse([arg]).ShowHelp);
    }

    [Theory]
    [InlineData("--api", "localhost:5262", "--api")]
    [InlineData("--api", "ftp://localhost", "--api")]
    [InlineData("--participants", "0", "--participants")]
    [InlineData("--participants", "300001", "--participants")]
    [InlineData("--participants", "ten", "--participants")]
    [InlineData("--duration", "30s", "--duration")]
    [InlineData("--send-interval", "0", "--send-interval")]
    [InlineData("--send-interval", "1.5s", "--send-interval")]
    [InlineData("--bad-share", "1.5", "--bad-share")]
    [InlineData("--bad-share", "-0.1", "--bad-share")]
    [InlineData("--event", "42", "--event")]
    public void Parse_InvalidValue_NamesTheOption(string name, string value, string expectedInError)
    {
        ParseResult result = SimulatorOptions.Parse([name, value]);

        Assert.Null(result.Options);
        Assert.Contains(expectedInError, result.Error);
    }

    [Theory]
    [InlineData(new[] { "--participants" }, "needs a value")]
    [InlineData(new[] { "--participants", "--keep" }, "needs a value")]
    [InlineData(new[] { "--keep=yes" }, "takes no value")]
    [InlineData(new[] { "--speed", "2" }, "Unknown option --speed")]
    [InlineData(new[] { "200" }, "Unexpected argument")]
    [InlineData(new[] { "--keep", "--keep" }, "twice")]
    public void Parse_MalformedCommandLine_GivesAnError(string[] args, string expectedInError)
    {
        Assert.Contains(expectedInError, SimulatorOptions.Parse(args).Error);
    }

    // An existing event has its own length and interval and is never deleted
    [Theory]
    [InlineData("--duration", "30m")]
    [InlineData("--send-interval", "10s")]
    public void Parse_FestivalOptionWithExistingEvent_GivesAnError(string name, string value)
    {
        ParseResult result = SimulatorOptions.Parse(["--event", Guid.NewGuid().ToString(), name, value]);

        Assert.Contains($"{name} only applies to a festival", result.Error);
    }

    [Fact]
    public void Parse_KeepWithExistingEvent_GivesAnError()
    {
        ParseResult result = SimulatorOptions.Parse(["--event", Guid.NewGuid().ToString(), "--keep"]);

        Assert.Contains("--keep only applies to a festival", result.Error);
    }

    // Load tests: up to 300,000 phones, or "auto" for enough to fill every zone's level
    [Fact]
    public void Parse_Participants_AcceptsAutoAndUpToTheMaximum()
    {
        Assert.Equal(300_000, Parsed("--participants", "300000").Participants);
        Assert.Null(Parsed("--participants", "auto").Participants);
        Assert.Null(Parsed("--participants=AUTO").Participants);
    }

    [Fact]
    public void Parse_NoChurn_IsRead()
    {
        Assert.False(Parsed("--no-churn").Churn);
        Assert.Contains("takes no value", SimulatorOptions.Parse(["--no-churn=yes"]).Error);
    }

    [Fact]
    public void Parse_AllRunning_IsRead()
    {
        Assert.True(Parsed("--all-running").AllRunning);
        Assert.True(Parsed("--all-running", "--participants", "5000").AllRunning);
    }

    [Theory]
    [InlineData(new[] { "--all-running", "--event", "0b9f6f5e-0f0a-4c33-9a5e-2d3c1f0e7a11" }, "cannot be used together")]
    [InlineData(new[] { "--all-running", "--keep" }, "--keep only applies to a festival the simulator creates, not with --all-running")]
    [InlineData(new[] { "--all-running", "--duration", "1h" }, "--duration only applies to a festival")]
    [InlineData(new[] { "--all-running=yes" }, "takes no value")]
    public void Parse_AllRunningWithAFestivalOption_GivesAnError(string[] args, string expectedInError)
    {
        Assert.Contains(expectedInError, SimulatorOptions.Parse(args).Error);
    }

    // ID-19: the simulator signs in; the account defaults to the pre-created organizer
    [Fact]
    public void Parse_Username_DefaultsToOrganizerAndCanBeGiven()
    {
        Assert.Equal("organizer", Parsed().Username);
        Assert.Equal("test-organizer", Parsed("--username", " test-organizer ").Username);
    }

    // The password is never an option, so it cannot end up in the shell's history
    [Fact]
    public void Parse_Password_IsNotAnOption()
    {
        Assert.NotNull(SimulatorOptions.Parse(["--password", "secret"]).Error);
        Assert.Equal("", Parsed().Password);
    }

    private static SimulatorOptions Parsed(params string[] args)
    {
        ParseResult result = SimulatorOptions.Parse(args);
        Assert.Null(result.Error);
        return Assert.IsType<SimulatorOptions>(result.Options);
    }
}
