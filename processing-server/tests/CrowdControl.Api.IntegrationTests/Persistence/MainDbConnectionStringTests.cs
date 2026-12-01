using CrowdControl.Infrastructure.Persistence;
using Npgsql;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// The MainDb connection string can be docker's Npgsql format or the URL Neon hands out.
/// </summary>
public class MainDbConnectionStringTests
{
    [Fact]
    public void Normalize_NpgsqlFormat_IsReturnedUnchanged()
    {
        const string docker = "Host=localhost;Port=5434;Database=maindb;Username=crowdcontrol;Password=crowdcontrol";

        Assert.Equal(docker, MainDbConnectionString.Normalize(docker));
    }

    [Fact]
    public void Normalize_NeonUrl_BecomesNpgsqlFormatWithSsl()
    {
        // Made-up values in the format Neon shows under "Connect"
        const string url = "postgresql://crowd_owner:s3cr%40t@ep-example-123456.eu-central-1.aws.neon.tech/maindb?sslmode=require&channel_binding=require";

        NpgsqlConnectionStringBuilder result = new NpgsqlConnectionStringBuilder(MainDbConnectionString.Normalize(url));

        Assert.Equal("ep-example-123456.eu-central-1.aws.neon.tech", result.Host);
        Assert.Equal(5432, result.Port);
        Assert.Equal("maindb", result.Database);
        Assert.Equal("crowd_owner", result.Username);
        // %40 in the URL is "@" in the password
        Assert.Equal("s3cr@t", result.Password);
        Assert.Equal(SslMode.Require, result.SslMode);
        Assert.Equal(ChannelBinding.Require, result.ChannelBinding);
    }

    [Fact]
    public void Normalize_UrlWithPortAndPostgresScheme_KeepsThePort()
    {
        NpgsqlConnectionStringBuilder result = new NpgsqlConnectionStringBuilder(
            MainDbConnectionString.Normalize("postgres://user:pw@db.example.com:6543/app"));

        Assert.Equal(6543, result.Port);
        Assert.Equal("app", result.Database);
    }

    [Fact]
    public void Normalize_UrlWithUnknownParameter_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            MainDbConnectionString.Normalize("postgresql://user:pw@host/db?options=project%3Dx"));
    }

    [Fact]
    public void Describe_LeavesOutThePassword()
    {
        string description = MainDbConnectionString.Describe(
            MainDbConnectionString.Normalize("postgresql://user:topsecret@host.neon.tech/maindb?sslmode=require"));

        Assert.Equal("host.neon.tech:5432/maindb", description);
        Assert.DoesNotContain("topsecret", description);
    }
}
