namespace OrdinaryGeeks.Atelier.Domain;

public class Vendor
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Handle { get; set; } = "";
    public string Craft { get; set; } = "";
    public string Location { get; set; } = "";
    public string Bio { get; set; } = "";
    public string IconKey { get; set; } = "scissors";
    public string PaletteBg { get; set; } = "#1A1A1A";
    public string PaletteAccent { get; set; } = "#C89968";
    public decimal Rating { get; set; }
    public int ReviewCount { get; set; }
    public bool RequiresApproval { get; set; }
    public short BufferMinutes { get; set; }
    public string TimeZoneId { get; set; } = "America/New_York";
    public DateTime CreatedAt { get; set; }

    public List<Service> Services { get; set; } = new();
}

public class Service
{
    public Guid Id { get; set; }
    public Guid VendorId { get; set; }
    public string Name { get; set; } = "";
    public int DurationMinutes { get; set; }
    public int PriceCents { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public short? SlotMinutesOverride { get; set; }

    public Vendor? Vendor { get; set; }
}

public class Subscription
{
    public Guid Id { get; set; }
    public string ClientId { get; set; } = "";
    public Guid VendorId { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }

    public Vendor? Vendor { get; set; }
}

public class Booking
{
    public Guid Id { get; set; }
    public string ClientId { get; set; } = "";
    public Guid VendorId { get; set; }
    public Guid ServiceId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Status { get; set; } = "pending";
    public string? ClientNote { get; set; }
    public string? VendorNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }

    public Vendor? Vendor { get; set; }
    public Service? Service { get; set; }
}
