using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.VersusConnect.Services;

namespace OrdinaryGeeks.Api.Controllers.VersusConnect;

/// <summary>
/// Resolves a free-text address to candidate lat/lng pairs the user can
/// pick from when hosting an event somewhere they aren't physically at.
/// Authenticated so anonymous bots can't burn through Nominatim's quota.
/// </summary>
[ApiController]
[Route("api/versusconnect/geocode")]
[Authorize]
[Tags("VersusConnect · Geocoding")]
public class VersusConnectGeocodingController : ControllerBase
{
    private readonly NominatimGeocoder _geocoder;
    public VersusConnectGeocodingController(NominatimGeocoder geocoder) { _geocoder = geocoder; }

    public record GeocodeDto(string DisplayName, double Latitude, double Longitude);

    [HttpGet]
    public async Task<ActionResult<List<GeocodeDto>>> Search([FromQuery] string q, [FromQuery] int limit = 5, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 3)
            return Ok(new List<GeocodeDto>());

        var results = await _geocoder.SearchAsync(q, limit, ct);
        return Ok(results.Select(r => new GeocodeDto(r.DisplayName, r.Latitude, r.Longitude)).ToList());
    }
}
