using System.Globalization;
using System.Text;

namespace SorrisoEmDia.Mobile.Services;

/// <summary>One event in iCalendar format (RFC 5545), which every calendar app opens.</summary>
public static class CalendarFile
{
    public static string For(DateTime start, TimeSpan duration, string title, string? location)
    {
        static string Utc(DateTime local) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZoneInfo.Local)
                .ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

        static string Escape(string text) =>
            text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", "\\n").Replace("\n", "\\n");

        var lines = new StringBuilder()
            .Append("BEGIN:VCALENDAR\r\n")
            .Append("VERSION:2.0\r\n")
            .Append("PRODID:-//Sorriso em Dia//PT\r\n")
            .Append("BEGIN:VEVENT\r\n")
            .Append(CultureInfo.InvariantCulture, $"UID:{Guid.NewGuid()}@sorrisoemdia\r\n")
            .Append(CultureInfo.InvariantCulture, $"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}\r\n")
            .Append(CultureInfo.InvariantCulture, $"DTSTART:{Utc(start)}\r\n")
            .Append(CultureInfo.InvariantCulture, $"DTEND:{Utc(start + duration)}\r\n")
            .Append(CultureInfo.InvariantCulture, $"SUMMARY:{Escape(title)}\r\n");
        if (!string.IsNullOrWhiteSpace(location)) lines.Append(CultureInfo.InvariantCulture, $"LOCATION:{Escape(location)}\r\n");
        return lines.Append("END:VEVENT\r\nEND:VCALENDAR\r\n").ToString();
    }
}
