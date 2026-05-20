namespace OrdinaryGeeks.PriceProof.Domain;

public class Retailer
{
    public int RetailerId { get; set; }
    public string Name { get; set; } = null!;
    public string NormalizedName { get; set; } = null!;
    public string? Domain { get; set; }
    public string? LogoUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class Item
{
    public long ItemId { get; set; }
    public string CanonicalName { get; set; } = null!;
    public string? Brand { get; set; }
    public string? Category { get; set; }
    public string? Barcode { get; set; }
    public string? Sku { get; set; }
    public string? Description { get; set; }
    public string? DefaultImageUrl { get; set; }
    public string CreatedByUserId { get; set; } = null!;
    public bool IsPublic { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public string Slug { get; set; } = null!;
    public ItemPriceAnalysis? Analysis { get; set; }
    public ICollection<PriceEntry> PriceEntries { get; set; } = new List<PriceEntry>();
}

public class Source
{
    public long SourceId { get; set; }
    public int RetailerId { get; set; }
    public Retailer Retailer { get; set; } = null!;
    public SourceType SourceType { get; set; }
    public string? Url { get; set; }
    public string? StoreLabel { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PriceEntry
{
    public long PriceEntryId { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long SourceId { get; set; }
    public Source Source { get; set; } = null!;
    public string SubmittedByUserId { get; set; } = null!;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? OriginalPrice { get; set; }
    public bool IsAdvertisedSale { get; set; }
    public string? SaleLabel { get; set; }
    public bool? InStock { get; set; }
    public DateTime ObservedAt { get; set; }
    public string? LocalPhotoRef { get; set; }
    public string? PhotoUrl { get; set; }
    public bool PhotoIsPublic { get; set; }
    public string? Notes { get; set; }
    public PriceEntryStatus Status { get; set; } = PriceEntryStatus.Active;
    public int SubmitterReputation { get; set; }
    public int ReportCount { get; set; }
    public bool OutlierFlag { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ItemPriceAnalysis
{
    public long ItemId { get; set; }
    public decimal? AllTimeLowPrice { get; set; }
    public decimal? AllTimeHighPrice { get; set; }
    public decimal? Median90DayPrice { get; set; }
    public decimal? Mean90DayPrice { get; set; }
    public decimal? StdDev90DayPrice { get; set; }
    public decimal? CurrentLowestPrice { get; set; }
    public DateTime? LastObservedAt { get; set; }
    public int TotalEntries { get; set; }
    public DateTime LastAnalyzedAt { get; set; }
}

public class SaleEvent
{
    public int SaleEventId { get; set; }
    public string Name { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Region { get; set; }
}

public class FakeSaleFlag
{
    public long FlagId { get; set; }
    public long PriceEntryId { get; set; }
    public long ItemId { get; set; }
    public string FlagType { get; set; } = null!;
    public string Verdict { get; set; } = null!;
    public decimal? TrueDiscountPct { get; set; }
    public decimal? AdvertisedDiscountPct { get; set; }
    public string? Detail { get; set; }
    public DateTime DetectedAt { get; set; }
}

public class PriceEntryReport
{
    public long ReportId { get; set; }
    public long PriceEntryId { get; set; }
    public string ReportedByUserId { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public string? Detail { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public class UserReputation
{
    public string UserId { get; set; } = null!;
    public int Score { get; set; }
    public int SubmissionCount { get; set; }
    public int AcceptedCount { get; set; }
    public int RejectedCount { get; set; }
    public int UpheldReportCount { get; set; }
    public ReputationTier Tier { get; set; } = ReputationTier.New;
    public DateTime LastUpdatedAt { get; set; }
}
