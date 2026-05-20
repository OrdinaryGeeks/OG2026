namespace OrdinaryGeeks.Atelier.Domain;

public class Review
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string ClientId { get; set; } = "";
    public Guid VendorId { get; set; }
    public byte Rating { get; set; }
    public string? Body { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }

    public Booking? Booking { get; set; }
    public Vendor? Vendor { get; set; }
}
