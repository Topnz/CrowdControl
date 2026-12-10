using Npgsql;

namespace CrowdControl.Infrastructure.Persistence;

/// <summary>
/// Reads the "MainDb" connection string. Accepts both Npgsql's format
/// (<c>Host=…;Database=…;Username=…;Password=…</c>), used for docker's main-db, and the URL that
/// hosted PostgreSQL such as Neon hands out
/// (<c>postgresql://user:password@host/database?sslmode=require</c>), which Npgsql cannot read itself.
/// </summary>
public static class MainDbConnectionString
{
    private const int DefaultPort = 5432;

    /// <summary>
    /// The connection string in Npgsql's format; a postgresql:// or postgres:// URL is converted,
    /// anything else is returned trimmed.
    /// </summary>
    public static string Normalize(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        string trimmed = connectionString.Trim();
        bool isUrl = trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
                     || trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase);
        return isUrl ? FromUrl(trimmed) : trimmed;
    }

    /// <summary>Host and database without the password, for log lines.</summary>
    public static string Describe(string normalizedConnectionString)
    {
        NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder(normalizedConnectionString);
        return $"{builder.Host}:{builder.Port}/{builder.Database}";
    }

    private static string FromUrl(string url)
    {
        // Uri cannot parse the "postgresql" scheme's user info reliably with every character in a
        // password, so the parts are split by hand and URL-decoded
        Uri uri = new Uri(url);
        string[] userInfo = uri.UserInfo.Split(':', 2);

        NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port < 0 ? DefaultPort : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null
        };

        foreach ((string key, string value) in QueryParameters(uri.Query))
        {
            switch (key.ToLowerInvariant())
            {
                case "sslmode":
                    builder.SslMode = Enum.Parse<SslMode>(value.Replace("-", ""), ignoreCase: true);
                    break;
                case "channel_binding":
                    builder.ChannelBinding = Enum.Parse<ChannelBinding>(value, ignoreCase: true);
                    break;
                default:
                    throw new ArgumentException(
                        $"Unsupported parameter '{key}' in the MainDb connection URL", nameof(url));
            }
        }

        return builder.ConnectionString;
    }

    private static IEnumerable<(string Key, string Value)> QueryParameters(string query)
    {
        foreach (string pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);
            yield return (Uri.UnescapeDataString(parts[0]), parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "");
        }
    }
}
