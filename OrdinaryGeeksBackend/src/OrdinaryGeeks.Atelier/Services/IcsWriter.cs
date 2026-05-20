using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Atelier.Domain;

namespace OrdinaryGeeks.Atelier.Services;

/// <summary>
/// Builds RFC 5545 iCalendar feeds for a set of bookings.
/// Times are emitted as UTC (DTSTART:...Z) so clients localize themselves.
/// </summary>
public static class IcsWriter
{
    public static string Build(
        string calendarName,
        IEnumerable<Booking> bookings,
        bool forVendor)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BEGIN:VCALENDAR");
        sb.AppendLine("VERSION:2.0");
        sb.AppendLine("PRODID:-//Atelier//Bookings//EN");
        sb.AppendLine("CALSCALE:GREGORIAN");
        sb.AppendLine("METHOD:PUBLISH");
        AppendFold(sb, $"X-WR-CALNAME:{calendarName}");

        foreach (var b in bookings)
        {
            // Only emit bookings the recipient should actually see on their calendar.
            if (forVendor)
            {
                if (b.Status is not ("confirmed" or "pending")) continue;
            }
            else
            {
                if (b.Status != "confirmed") continue;
            }

            var summary = forVendor
                ? $"{b.Service?.Name ?? "Booking"} — Client"
                : $"{b.Service?.Name ?? "Booking"} @ {b.Vendor?.Name ?? "Atelier"}";

            var descriptionParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(b.ClientNote))
                descriptionParts.Add($"Note from client: {b.ClientNote}");
            if (!string.IsNullOrWhiteSpace(b.VendorNote))
                descriptionParts.Add($"Note from vendor: {b.VendorNote}");
            descriptionParts.Add($"Status: {b.Status}");
            var description = string.Join(@"\n", descriptionParts);

            sb.AppendLine("BEGIN:VEVENT");
            AppendFold(sb, $"UID:{b.Id}@atelier");
            sb.AppendLine($"DTSTAMP:{FormatUtc(DateTime.UtcNow)}");
            sb.AppendLine($"DTSTART:{FormatUtc(b.StartsAt)}");
            sb.AppendLine($"DTEND:{FormatUtc(b.EndsAt)}");
            AppendFold(sb, $"SUMMARY:{Escape(summary)}");
            if (description.Length > 0)
                AppendFold(sb, $"DESCRIPTION:{Escape(description)}");
            if (!string.IsNullOrWhiteSpace(b.Vendor?.Location))
                AppendFold(sb, $"LOCATION:{Escape(b.Vendor.Location)}");
            sb.AppendLine($"STATUS:{(b.Status == "confirmed" ? "CONFIRMED" : "TENTATIVE")}");
            sb.AppendLine("END:VEVENT");
        }

        sb.AppendLine("END:VCALENDAR");
        return sb.ToString();
    }

    // RFC 5545 line folding: lines must be ≤75 octets; continuations begin with a space.
    private static void AppendFold(StringBuilder sb, string line)
    {
        const int max = 75;
        if (line.Length <= max) { sb.AppendLine(line); return; }
        sb.AppendLine(line[..max]);
        var rest = line[max..];
        while (rest.Length > max - 1)
        {
            sb.AppendLine(" " + rest[..(max - 1)]);
            rest = rest[(max - 1)..];
        }
        if (rest.Length > 0) sb.AppendLine(" " + rest);
    }

    private static string FormatUtc(DateTime dt) =>
        DateTime.SpecifyKind(dt, DateTimeKind.Utc).ToString("yyyyMMddTHHmmssZ");

    private static string Escape(string value) =>
        value
            .Replace("\\", "\\\\")
            .Replace(";", "\\;")
            .Replace(",", "\\,")
            .Replace("\n", "\\n");
}
