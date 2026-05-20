
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Domain;


namespace OrdinaryGeeks.PriceProof.Persistence;

public class PriceProofDbContext : DbContext
{
    public PriceProofDbContext(DbContextOptions<PriceProofDbContext> options) : base(options) { }

    public DbSet<Retailer>            Retailers          => Set<Retailer>();
    public DbSet<Item>                Items              => Set<Item>();
    public DbSet<Source>              Sources            => Set<Source>();
    public DbSet<PriceEntry>          PriceEntries       => Set<PriceEntry>();
    public DbSet<ItemPriceAnalysis>   ItemPriceAnalyses  => Set<ItemPriceAnalysis>();
    public DbSet<SaleEvent>           SaleEvents         => Set<SaleEvent>();
    public DbSet<FakeSaleFlag>        FakeSaleFlags      => Set<FakeSaleFlag>();
    public DbSet<PriceEntryReport>    PriceEntryReports  => Set<PriceEntryReport>();
    public DbSet<UserReputation>      UserReputations    => Set<UserReputation>();
    public DbSet<Watchlist>           Watchlists         => Set<Watchlist>();
    public DbSet<NotificationDevice>  NotificationDevices=> Set<NotificationDevice>();
    public DbSet<NotificationEvent>   NotificationEvents => Set<NotificationEvent>();
    public DbSet<ScrapeTarget>        ScrapeTargets      => Set<ScrapeTarget>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema("priceproof");

        b.Entity<Retailer>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.NormalizedName).IsUnique();
            e.HasIndex(x => x.Domain);
            e.Property(x => x.Domain).HasMaxLength(255);
            e.Property(x => x.LogoUrl).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<Item>(e =>
        {
            e.Property(x => x.CanonicalName).HasMaxLength(300).IsRequired();
            e.Property(x => x.Brand).HasMaxLength(150);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Barcode).HasMaxLength(50);
            e.Property(x => x.Sku).HasMaxLength(100);
            e.Property(x => x.DefaultImageUrl).HasMaxLength(500);
            e.Property(x => x.Slug).HasMaxLength(350).IsRequired();
            e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Barcode);
            e.HasIndex(x => x.Category);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.Analysis)
                .WithOne()
                .HasForeignKey<ItemPriceAnalysis>(a => a.ItemId);
        });

        b.Entity<Source>(e =>
        {
            e.Property(x => x.SourceType).HasConversion<byte>();
            e.Property(x => x.Url).HasMaxLength(2000);
            e.Property(x => x.StoreLabel).HasMaxLength(200);
            e.Property(x => x.AddressLine).HasMaxLength(300);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Region).HasMaxLength(100);
            e.Property(x => x.PostalCode).HasMaxLength(20);
            e.Property(x => x.Country).HasMaxLength(100);
            e.Property(x => x.Latitude).HasPrecision(9, 6);
            e.Property(x => x.Longitude).HasPrecision(9, 6);
            e.HasIndex(x => x.RetailerId);
            e.HasIndex(x => new { x.Latitude, x.Longitude });
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<PriceEntry>(e =>
        {
            e.Property(x => x.Price).HasPrecision(12, 2);
            e.Property(x => x.OriginalPrice).HasPrecision(12, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.SaleLabel).HasMaxLength(200);
            e.Property(x => x.LocalPhotoRef).HasMaxLength(300);
            e.Property(x => x.PhotoUrl).HasMaxLength(500);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.SubmittedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasConversion<byte>();
            e.HasIndex(x => new { x.ItemId, x.ObservedAt }).IsDescending(false, true);
            e.HasIndex(x => x.SourceId);
            e.HasIndex(x => x.SubmittedByUserId);
            e.HasIndex(x => x.Status);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<ItemPriceAnalysis>(e =>
        {
            e.HasKey(x => x.ItemId);
            e.Property(x => x.AllTimeLowPrice).HasPrecision(12, 2);
            e.Property(x => x.AllTimeHighPrice).HasPrecision(12, 2);
            e.Property(x => x.Median90DayPrice).HasPrecision(12, 2);
            e.Property(x => x.Mean90DayPrice).HasPrecision(12, 2);
            e.Property(x => x.StdDev90DayPrice).HasPrecision(12, 2);
            e.Property(x => x.CurrentLowestPrice).HasPrecision(12, 2);
            e.Property(x => x.LastAnalyzedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<SaleEvent>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Region).HasMaxLength(50);
            e.HasIndex(x => new { x.StartDate, x.EndDate });
        });

        b.Entity<FakeSaleFlag>(e =>
        {
            e.HasKey(x => x.FlagId);
            e.Property(x => x.FlagType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Verdict).HasMaxLength(20).IsRequired();
            e.Property(x => x.TrueDiscountPct).HasPrecision(7, 2);
            e.Property(x => x.AdvertisedDiscountPct).HasPrecision(7, 2);
            e.Property(x => x.Detail).HasMaxLength(2000);
            e.HasIndex(x => x.ItemId);
            e.HasIndex(x => x.PriceEntryId);
            e.Property(x => x.DetectedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<PriceEntryReport>(e =>
        {
            e.HasKey(x => x.ReportId);
            e.Property(x => x.Reason).HasMaxLength(50).IsRequired();
            e.Property(x => x.Detail).HasMaxLength(1000);
            e.Property(x => x.ReportedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Status).HasConversion<byte>();
            e.HasIndex(x => x.PriceEntryId);
            e.HasIndex(x => x.Status);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<UserReputation>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Tier).HasConversion<byte>();
            e.Property(x => x.LastUpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Score).IsDescending();
        });

        b.Entity<Watchlist>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.TargetPrice).HasPrecision(12, 2);
            e.HasIndex(x => new { x.UserId, x.ItemId }).IsUnique();
            e.HasIndex(x => x.ItemId);
            e.HasIndex(x => x.UserId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId);
        });

        b.Entity<NotificationDevice>(e =>
        {
            e.HasKey(x => x.DeviceId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.PushToken).HasMaxLength(500).IsRequired();
            e.Property(x => x.DeviceLabel).HasMaxLength(200);
            e.Property(x => x.AppVersion).HasMaxLength(50);
            e.Property(x => x.Platform).HasConversion<byte>();
            e.HasIndex(x => x.PushToken).IsUnique();
            e.HasIndex(x => x.UserId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.LastSeenAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<NotificationEvent>(e =>
        {
            e.HasKey(x => x.NotificationId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.EventType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasMaxLength(500).IsRequired();
            e.Property(x => x.DeepLinkSlug).HasMaxLength(350);
            e.HasIndex(x => new { x.UserId, x.SentAt }).IsDescending(false, true);
            e.HasIndex(x => x.ItemId);
            e.Property(x => x.SentAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<ScrapeTarget>(e =>
        {
            e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Url).HasMaxLength(2000).IsRequired();
            e.Property(x => x.LastStatus).HasMaxLength(30);
            e.Property(x => x.ParserStrategy).HasMaxLength(50).IsRequired();
            e.Property(x => x.PriceSelector).HasMaxLength(500);
            e.HasIndex(x => new { x.NextRunAt, x.Enabled });
            e.HasIndex(x => x.ItemId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId);
            e.HasOne(x => x.Source).WithMany().HasForeignKey(x => x.SourceId);
        });
    }
}
