using System.Text.Json;
using System.Text.Json.Serialization;

namespace Maskhur.Api.Helpers;

/// <summary>
/// SQL Server returns dates with no time zone, so JSON used to carry "2026-12-08T16:07:00" with no "Z".
/// Phones, browsers and the portal then read that as THEIR local time (3 hours wrong in Riyadh) and, for example,
/// treated a fresh redemption request as already expired. Every date is stored in UTC, so it is always sent with a "Z".
/// </summary>
public class UtcDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var d = reader.GetDateTime();
        return d.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : d.ToUniversalTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var u = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        writer.WriteStringValue(u.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'"));
    }
}

public class UtcNullableDateTimeConverter : JsonConverter<DateTime?>
{
    private static readonly UtcDateTimeConverter Inner = new();

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Null ? null : Inner.Read(ref reader, typeof(DateTime), options);

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value is null) writer.WriteNullValue();
        else Inner.Write(writer, value.Value, options);
    }
}
