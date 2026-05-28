namespace OrdinaryGeeks.VersusConnect.Services;

/// <summary>
/// Lightweight geo helpers. We don't pull in NetTopologySuite because the
/// VersusConnect query pattern is "find events within radius R of point P
/// in the next N days" — small N, modest result count. A bounding-box
/// prefilter at the database (fast on the existing lat/lng index) plus a
/// haversine distance pass in C# is sufficient for v1 and avoids dragging
/// SQL Server's spatial types into the schema.
/// </summary>
public static class GeoMath
{
    public const double EarthRadiusKm = 6371.0088;

    public static double Haversine(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = ToRad(lat2 - lat1);
        var dLng = ToRad(lng2 - lng1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2))
            * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusKm * c;
    }

    /// <summary>
    /// Returns the (south, west, north, east) bbox that contains every point
    /// within <paramref name="radiusKm"/> of (<paramref name="lat"/>, <paramref name="lng"/>).
    /// At extreme latitudes the longitude spread is approximated generously
    /// — callers do a precise haversine pass after the bbox prefilter.
    /// </summary>
    public static (double south, double west, double north, double east) BoundingBox(double lat, double lng, double radiusKm)
    {
        var latDelta = radiusKm / 111.045; // ~111 km per degree of latitude
        // 1 degree of longitude ≈ 111 km * cos(latitude). Guard near the poles
        // so the prefilter never collapses to zero width (we'd otherwise drop
        // legitimate matches the haversine pass would have kept).
        var cosLat = Math.Max(Math.Cos(ToRad(lat)), 0.01);
        var lngDelta = radiusKm / (111.045 * cosLat);
        return (lat - latDelta, lng - lngDelta, lat + latDelta, lng + lngDelta);
    }

    private static double ToRad(double deg) => deg * Math.PI / 180.0;
}
