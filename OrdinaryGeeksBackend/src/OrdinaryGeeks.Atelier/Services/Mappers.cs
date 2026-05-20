using OrdinaryGeeks.Atelier.Dtos;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Atelier.Domain;

namespace OrdinaryGeeks.Atelier.Services;

public static class Mappers
{
    public static ServiceDto ToDto(this Service s) =>
        new(s.Id, s.Name, s.DurationMinutes, s.PriceCents,
            s.SortOrder, s.IsActive, s.SlotMinutesOverride);

    public static VendorDto ToDto(this Vendor v, int waitlist = 0) =>
        new(
            v.Id, v.Name, v.Handle, v.Craft, v.Location, v.Bio,
            v.IconKey, v.PaletteBg, v.PaletteAccent,
            v.Rating, v.ReviewCount, v.RequiresApproval,
            v.TimeZoneId, v.BufferMinutes, waitlist,
            v.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.SortOrder)
                .Select(ToDto)
                .ToList()
        );

    public static SubscriptionDto ToDto(this Subscription s) =>
        new(s.Id, s.ClientId, s.VendorId,
            "",
            s.Status, s.CreatedAt, s.DecidedAt);

    public static BookingDto ToDto(this Booking b) =>
        new(b.Id, b.ClientId, b.VendorId, b.ServiceId,
            "",
            b.Vendor?.Name ?? "",
            b.Service?.Name ?? "",
            b.StartsAt, b.EndsAt, b.Status,
            b.ClientNote, b.VendorNote,
            b.CreatedAt, b.DecidedAt);

    public static ReviewDto ToDto(this Review r) =>
        new(r.Id, r.BookingId, r.VendorId, r.ClientId,
            "",
            r.Rating, r.Body, r.CreatedAt, r.EditedAt);
}
