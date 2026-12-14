// namespace Maskhur.Api.Data;

// /// <summary>Lets you paste the address exactly as Neon / Supabase show it (postgresql://user:pass@host/db?sslmode=require).</summary>
// public static class PostgresConnection
// {
//     public static string Normalize(string? value)
//     {
//         var v = (value ?? string.Empty).Trim();
//         if (!v.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) && !v.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
//             return v;   // already "Host=...;Database=...;Username=...;Password=..."
//         var uri = new Uri(v);
//         var user = Uri.UnescapeDataString(uri.UserInfo.Split(':')[0]);
//         var pass = uri.UserInfo.Contains(':') ? Uri.UnescapeDataString(uri.UserInfo[(uri.UserInfo.IndexOf(':') + 1)..]) : string.Empty;
//         var port = uri.Port > 0 ? uri.Port : 5432;
//         var db = uri.AbsolutePath.Trim('/');
//         return $"Host={uri.Host};Port={port};Database={db};Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true;Timeout=60;Command Timeout=60";
//     }
// }

using Npgsql;

namespace Maskhur.Api.Data;

/// <summary>
/// Lets you paste the address exactly as Neon / Supabase / Timescale show it (postgresql://user:pass@host:port/db?sslmode=require).
/// If the address has no password (Timescale often hides it) put it in the setting Database__Password.
/// </summary>
public static class PostgresConnection
{
    public static string Normalize(string? value, string? passwordSetting = null)
    {
        var v = (value ?? string.Empty).Trim().Trim('"', '\'');
        if (v.Length == 0) throw new InvalidOperationException("ConnectionStrings__DefaultConnection is empty. Paste the database address into Render.");

        string user, pass, host, db; int port = 5432;
        var schemeEnd = v.IndexOf("://", StringComparison.Ordinal);
        if (schemeEnd < 0)
        {
            // "Host=...;Database=...;Username=...;Password=..." style
            var b = new NpgsqlConnectionStringBuilder(v);
            if (string.IsNullOrEmpty(b.Password) && !string.IsNullOrEmpty(passwordSetting)) b.Password = passwordSetting;
            if (string.IsNullOrEmpty(b.Password)) throw NoPassword();
            return b.ConnectionString;
        }

        var rest = v[(schemeEnd + 3)..];
        var at = rest.LastIndexOf('@');                       // the password may itself contain @ : / ?
        var userInfo = at >= 0 ? rest[..at] : string.Empty;
        var hostPart = at >= 0 ? rest[(at + 1)..] : rest;
        var colon = userInfo.IndexOf(':');
        user = Uri.UnescapeDataString(colon >= 0 ? userInfo[..colon] : userInfo);
        pass = colon >= 0 ? Uri.UnescapeDataString(userInfo[(colon + 1)..]) : string.Empty;
        var q = hostPart.IndexOf('?');
        if (q >= 0) hostPart = hostPart[..q];
        var slash = hostPart.IndexOf('/');
        db = slash >= 0 ? hostPart[(slash + 1)..] : "postgres";
        var hostPort = slash >= 0 ? hostPart[..slash] : hostPart;
        var pc = hostPort.LastIndexOf(':');
        if (pc >= 0 && int.TryParse(hostPort[(pc + 1)..], out var parsed)) { port = parsed; host = hostPort[..pc]; } else host = hostPort;

        if (string.IsNullOrEmpty(pass) || pass.Equals("PASSWORD", StringComparison.OrdinalIgnoreCase) || pass.All(c => c == '*' || c == 'x'))
            pass = passwordSetting ?? string.Empty;
        if (string.IsNullOrEmpty(pass)) throw NoPassword();

        var cs = new NpgsqlConnectionStringBuilder
        {
            Host = host, Port = port, Database = db, Username = user, Password = pass,
            SslMode = SslMode.Require, TrustServerCertificate = true, Timeout = 60, CommandTimeout = 60
        };
        return cs.ConnectionString;
    }

    private static InvalidOperationException NoPassword() => new(
        "The database address has no password. Either paste the full address with the password inside it, or add the password in the Render setting Database__Password.");
}