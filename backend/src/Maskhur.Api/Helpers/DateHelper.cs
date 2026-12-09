namespace Maskhur.Api.Helpers;

public static class DateHelper
{
    /// <summary>A date typed in a form arrives without a time zone; treat it as UTC instead of shifting it by the server's zone.</summary>
    public static DateTime AsUtc(DateTime d) => d.Kind switch
    {
        DateTimeKind.Utc => d,
        DateTimeKind.Local => d.ToUniversalTime(),
        _ => DateTime.SpecifyKind(d, DateTimeKind.Utc)
    };

    /// <summary>For an "ends on" value: a date with no time means the end of that day.</summary>
    public static DateTime AsUtcEndOfDay(DateTime d)
    {
        var u = AsUtc(d);
        return u.TimeOfDay == TimeSpan.Zero ? u.AddDays(1).AddTicks(-1) : u;
    }
}
