using Npgsql;

namespace MainMemo.Core.Data;

public static class ConnectionStrings
{
    private const int MaxPoolSize = 5; // OP-02

    /// <summary>Aceita a connection string do Npgsql ou a URL "postgresql://" que os provedores entregam.</summary>
    public static string Parse(string value)
    {
        var builder = value.StartsWith("postgres") ? FromUrl(value) : new NpgsqlConnectionStringBuilder(value);
        builder.MaxPoolSize = MaxPoolSize;
        return builder.ConnectionString;
    }

    private static NpgsqlConnectionStringBuilder FromUrl(string url)
    {
        var uri = new Uri(url);
        var credentials = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.Trim('/'),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : null,
        };

        if (uri.Query.Contains("sslmode=require"))
        {
            builder.SslMode = SslMode.Require;
        }

        return builder;
    }
}
