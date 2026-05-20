using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

/// <summary>
/// Read-only bookable-slot lookup for a (vendor, service) pair. The heavy
/// lifting lives in <see cref="AvailabilityService"/>; the controller is a
/// thin wrapper that maps query params and converts the service's
/// <see cref="AvailabilityDay"/> records into wire DTOs.
///
/// <para>
/// Anonymous read on purpose: vendor pages and client booking flows both
/// need this, and exposing it doesn't leak anything the public vendor
/// listing doesn't already imply.
/// </para>
/// </summary>
[ApiController]
[Route("api/atelier/vendors/{vendorId:guid}/availability")]
[Tags("Atelier · Availability")]
public class AvailabilityController : ControllerBase
{
    private readonly AvailabilityService _availability;

    public AvailabilityController(AvailabilityService availability)
    {
        _availability = availability;
    }

    /// <summary>Returns one entry per local-calendar day in [from, to], each
    /// carrying its list of UTC slot starts. Range is capped at 90 days by
    /// the service.</summary>
    /// <param name="vendorId">Parent vendor.</param>
    /// <param name="serviceId">Service whose duration drives slot generation.</param>
    /// <param name="from">First local date (vendor TZ), ISO yyyy-MM-dd. Defaults to today.</param>
    /// <param name="to">Last local date (vendor TZ), inclusive. Defaults to from+14 days.</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AvailabilityDayDto>>> Get(
        Guid vendorId,
        [FromQuery] Guid serviceId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        if (serviceId == Guid.Empty)
            return BadRequest(new { message = "serviceId is required." });

        var f = from ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var t = to ?? f.AddDays(14);

        try
        {
            var days = await _availability.GetAsync(vendorId, serviceId, f, t, ct);
            return days.Select(d => new AvailabilityDayDto(d.Date, d.Slots)).ToList();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
