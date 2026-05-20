namespace OrdinaryGeeks.CanvasVoices.Domain;

/// <summary>
/// A named place a group cares about — campaign HQ, a neighborhood corner,
/// a polling place. Any group member may create one. Coordinates are
/// stored as double (sufficient for ~1m precision and avoids the spatial-
/// types ceremony; the canvas use case is human-readable pins, not
/// geofencing).
/// </summary>
public class Location
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string CreatedByUserId { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public Group? Group { get; set; }
}
