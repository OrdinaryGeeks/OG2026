namespace OrdinaryGeeks.Atelier.Domain;

public class VendorScheduleRule
{
    public Guid Id { get; set; }
    public Guid VendorId { get; set; }
    public byte DayOfWeek { get; set; } // 0=Sun .. 6=Sat
    public short StartMinute { get; set; } // minutes since 00:00 local
    public short EndMinute { get; set; }
    public short SlotMinutes { get; set; } = 30;

    public Vendor? Vendor { get; set; }
}

public class VendorTimeOff
{
    public Guid Id { get; set; }
    public Guid VendorId { get; set; }
    public DateTime StartsAt { get; set; } // UTC
    public DateTime EndsAt { get; set; }   // UTC
    public string? Reason { get; set; }

    public Vendor? Vendor { get; set; }
}
