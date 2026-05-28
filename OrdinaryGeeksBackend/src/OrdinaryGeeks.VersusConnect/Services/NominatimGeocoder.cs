using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace OrdinaryGeeks.VersusConnect.Services;

public record GeocodeResult(string DisplayName, double Latitude, double Longitude);

/// <summary>
/// Address → lat/lng via OpenStreetMap's Nominatim public endpoint. We
/// proxy through the backend (rather than letting the SPA / mobile app
/// call Nominatim directly) so the User-Agent header — which Nominatim's
/// usage policy requires — stays under our control, and so we can layer
/// caching / rate-limiting later without a client update.
///
/// <para>Nominatim's policy: 1 request/second, real User-Agent, no bulk.
/// Per-user single-address lookups from a small user base satisfy that.</para>
/// </summary>
public class NominatimGeocoder
{
    public const string HttpClientName = "vc-nominatim";

    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<NominatimGeocoder> _log;

    public NominatimGeocoder(IHttpClientFactory httpFactory, ILogger<NominatimGeocoder> log)
    {
        _httpFactory = httpFactory;
        _log = log;
    }

    public async Task<IReadOnlyList<GeocodeResult>> SearchAsync(string query, int limit, CancellationToken ct)
    {
        var trimmed = (query ?? string.Empty).Trim();
        if (trimmed.Length < 3) return Array.Empty<GeocodeResult>();
        if (limit < 1) limit = 1;
        if (limit > 10) limit = 10;

        var http = _httpFactory.CreateClient(HttpClientName);
        var url = $"search?q={Uri.EscapeDataString(trimmed)}&format=jsonv2&addressdetails=0&limit={limit}";

        try
        {
            var rows = await http.GetFromJsonAsync<List<NominatimRow>>(url, ct);
            if (rows is null) return Array.Empty<GeocodeResult>();

            var results = new List<GeocodeResult>(rows.Count);
            foreach (var r in rows)
            {
                if (!double.TryParse(r.Lat, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat)) continue;
                if (!double.TryParse(r.Lon, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lng)) continue;
                results.Add(new GeocodeResult(r.DisplayName ?? trimmed, lat, lng));
            }
            return results;
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Nominatim geocode failed for query {Query}", trimmed);
            return Array.Empty<GeocodeResult>();
        }
    }

    private sealed class NominatimRow
    {
        public string? Lat { get; set; }
        public string? Lon { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}
