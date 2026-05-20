using OrdinaryGeeks.Atelier.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Atelier.Services;

public record AvailabilityDay(DateOnly Date, List<DateTime> Slots);

/// <summary>
/// Computes bookable slots for a specific service over a date range.
///
/// • Weekly rules (VendorScheduleRules) define open windows in the vendor's
///   local time zone.
/// • A Service may override the schedule's slot length via SlotMinutesOverride.
/// • Vendor.BufferMinutes pads each busy block on both sides, so a 30-min
///   buffer means a 14:00 appointment blocks the slot at 13:30 too.
/// • VendorTimeOff (UTC) subtracts from the windows.
/// • Bookings (pending or confirmed) consume slots so two clients can't
///   request the same time while a vendor is deciding.
///
/// All slot starts returned are UTC. The Date field is the vendor-local
/// calendar date the slots belong to.
/// </summary>
public class AvailabilityService
{
    private readonly AtelierDbContext _db;

    public AvailabilityService(AtelierDbContext db) => _db = db;

    public async Task<List<AvailabilityDay>> GetAsync(
        Guid vendorId,
        Guid serviceId,
        DateOnly fromLocal,
        DateOnly toLocal,
        CancellationToken ct = default)
    {
        if (toLocal < fromLocal) (fromLocal, toLocal) = (toLocal, fromLocal);
        if (toLocal.DayNumber - fromLocal.DayNumber > 90)
            throw new ArgumentException("Range cannot exceed 90 days.");

        var vendor = await _db.Vendors
            .Where(v => v.Id == vendorId)
            .Select(v => new { v.Id, v.TimeZoneId, v.BufferMinutes })
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Vendor not found.");

        var service = await _db.Services
            .Where(s => s.Id == serviceId && s.VendorId == vendorId)
            .Select(s => new { s.DurationMinutes, s.SlotMinutesOverride })
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Service not found.");

        var tz = ResolveTimeZone(vendor.TimeZoneId);

        var rules = await _db.VendorScheduleRules
            .Where(r => r.VendorId == vendorId)
            .ToListAsync(ct);

        if (rules.Count == 0)
            return Enumerable.Range(0, toLocal.DayNumber - fromLocal.DayNumber + 1)
                .Select(i => new AvailabilityDay(fromLocal.AddDays(i), new List<DateTime>()))
                .ToList();

        var paddedStartUtc = TimeZoneInfo.ConvertTimeToUtc(
            fromLocal.ToDateTime(TimeOnly.MinValue), tz).AddDays(-1);
        var paddedEndUtc = TimeZoneInfo.ConvertTimeToUtc(
            toLocal.AddDays(1).ToDateTime(TimeOnly.MinValue), tz).AddDays(1);

        var timeOff = await _db.VendorTimeOff
            .Where(t => t.VendorId == vendorId
                        && t.EndsAt > paddedStartUtc
                        && t.StartsAt < paddedEndUtc)
            .Select(t => new { t.StartsAt, t.EndsAt })
            .ToListAsync(ct);

        var busy = await _db.Bookings
            .Where(b => b.VendorId == vendorId &&
                        (b.Status == "confirmed" || b.Status == "pending") &&
                        b.EndsAt > paddedStartUtc && b.StartsAt < paddedEndUtc)
            .Select(b => new { b.StartsAt, b.EndsAt })
            .ToListAsync(ct);

        // Pad busy windows by the vendor buffer on both ends.
        var buffer = TimeSpan.FromMinutes(vendor.BufferMinutes);
        var paddedBusy = busy
            .Select(b => (Start: b.StartsAt - buffer, End: b.EndsAt + buffer))
            .ToList();

        var rulesByDay = rules
            .GroupBy(r => r.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.StartMinute).ToList());

        var result = new List<AvailabilityDay>();
        var serviceSpan = TimeSpan.FromMinutes(service.DurationMinutes);
        var nowUtc = DateTime.UtcNow;

        for (var day = fromLocal; day <= toLocal; day = day.AddDays(1))
        {
            var slots = new List<DateTime>();
            var dow = (byte)day.DayOfWeek;
            if (!rulesByDay.TryGetValue(dow, out var dayRules))
            {
                result.Add(new AvailabilityDay(day, slots));
                continue;
            }

            foreach (var rule in dayRules)
            {
                // Service-level override takes precedence over the rule's slot length.
                var slotMinutes = service.SlotMinutesOverride ?? rule.SlotMinutes;

                var localStart = day.ToDateTime(TimeOnly.MinValue)
                    .AddMinutes(rule.StartMinute);
                var localEnd = day.ToDateTime(TimeOnly.MinValue)
                    .AddMinutes(rule.EndMinute);

                for (var localT = localStart;
                     localT.AddMinutes(service.DurationMinutes) <= localEnd;
                     localT = localT.AddMinutes(slotMinutes))
                {
                    DateTime utcStart;
                    try
                    {
                        utcStart = TimeZoneInfo.ConvertTimeToUtc(
                            DateTime.SpecifyKind(localT, DateTimeKind.Unspecified),
                            tz);
                    }
                    catch (ArgumentException)
                    {
                        continue; // invalid local time (DST gap)
                    }

                    if (utcStart < nowUtc) continue;

                    var utcEnd = utcStart + serviceSpan;

                    if (paddedBusy.Any(b => b.Start < utcEnd && b.End > utcStart))
                        continue;
                    if (timeOff.Any(o => o.StartsAt < utcEnd && o.EndsAt > utcStart))
                        continue;

                    slots.Add(utcStart);
                }
            }

            slots.Sort();
            result.Add(new AvailabilityDay(day, slots));
        }

        return result;
    }

    private static TimeZoneInfo ResolveTimeZone(string ianaOrWindows)
    {
        if (string.IsNullOrWhiteSpace(ianaOrWindows)) return TimeZoneInfo.Utc;
        try { return TimeZoneInfo.FindSystemTimeZoneById(ianaOrWindows); }
        catch (TimeZoneNotFoundException)
        {
            return ianaOrWindows switch
            {
                "America/New_York"    => TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time"),
                "America/Chicago"     => TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time"),
                "America/Denver"      => TimeZoneInfo.FindSystemTimeZoneById("Mountain Standard Time"),
                "America/Los_Angeles" => TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time"),
                "Europe/London"       => TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time"),
                "Europe/Paris"        => TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time"),
                _                     => TimeZoneInfo.Utc,
            };
        }
    }
}
