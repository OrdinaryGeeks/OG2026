namespace OrdinaryGeeks.CanvasVoices.Domain;

/// <summary>
/// A point-in-time location ping from a canvasser. Captured by the mobile
/// app when the user taps "I'm here now" during canvas work. GroupId is
/// optional — a user can log a personal check-in without scoping it to a
/// group context. LocationId is also optional and soft-links to a known
/// <see cref="Location"/> when the ping is near one (proximity match is
/// done at write time; we don't recompute as Locations move because they
/// don't move).
/// </summary>
public class CheckIn
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public Guid? GroupId { get; set; }
    public Guid? LocationId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime CapturedAt { get; set; }
    public string Notes { get; set; } = "";
}
