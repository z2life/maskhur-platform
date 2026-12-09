namespace Maskhur.Api.Data;

/// <summary>Lets you paste the address exactly as Neon / Supabase show it (postgresql://user:pass@host/db?sslmode=require).</summary>
public static class PostgresConnection
{
    public static string Normalize(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (!v.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) && !v.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return v;   // already "Host=...;Database=...;Username=...;Password=..."
        var uri = new Uri(v);
        var user = Uri.UnescapeDataString(uri.UserInfo.Split(':')[0]);
        var pass = uri.UserInfo.Contains(':') ? Uri.UnescapeDataString(uri.UserInfo[(uri.UserInfo.IndexOf(':') + 1)..]) : string.Empty;
        var port = uri.Port > 0 ? uri.Port : 5432;
        var db = uri.AbsolutePath.Trim('/');
        return $"Host={uri.Host};Port={port};Database={db};Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true;Timeout=60;Command Timeout=60";
    }
}
