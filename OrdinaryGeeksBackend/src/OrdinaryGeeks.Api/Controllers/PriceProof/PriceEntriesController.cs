using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Dtos;
using OrdinaryGeeks.PriceProof.Detection;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Photos;
using OrdinaryGeeks.PriceProof.Reputation;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/items/{itemId:long}/prices")]
public class PriceEntriesController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    private readonly FakeSaleDetector _detector;
    private readonly IReputationService _reputation;
    private readonly IPhotoStorage _photos;

    public PriceEntriesController(
        PriceProofDbContext db,
        FakeSaleDetector detector,
        IReputationService reputation,
        IPhotoStorage photos)
    {
        _db = db;
        _detector = detector;
        _reputation = reputation;
        _photos = photos;
    }

    /// <summary>
    /// Submit a new price observation. Photos are passed in three ways:
    /// 1. Not at all (LocalPhotoRef and PhotoUrl both null) — text-only entry.
    /// 2. LocalPhotoRef only — photo lives on the user's device. Server records the ID.
    /// 3. PhotoUrl + PhotoIsPublic=true — user opted in; the photo URL was obtained
    ///    by first calling POST /api/items/{itemId}/prices/photo to upload.
    /// </summary>
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<PriceEntryResponse>> Submit(long itemId, [FromBody] CreatePriceEntryRequest req)
    {
        var item = await _db.Items.FindAsync(itemId);
        if (item == null) return NotFound(new { message = "Item not found." });

        var userId = User.GetUserId();
        var rep = await _db.UserReputations.FindAsync(userId);
        if (rep == null)
        {
            rep = new UserReputation { UserId = userId };
            _db.UserReputations.Add(rep);
        }

        var source = await ResolveSource(req.Source);

        var entry = new PriceEntry
        {
            ItemId = itemId,
            SourceId = source.SourceId,
            SubmittedByUserId = userId,
            Price = req.Price,
            Currency = (req.Currency ?? "USD").ToUpperInvariant(),
            OriginalPrice = req.OriginalPrice,
            IsAdvertisedSale = req.IsAdvertisedSale,
            SaleLabel = req.SaleLabel,
            InStock = req.InStock,
            ObservedAt = req.ObservedAt,
            LocalPhotoRef = req.LocalPhotoRef,
            PhotoUrl = req.PhotoIsPublic ? req.PhotoUrl : null,
            PhotoIsPublic = req.PhotoIsPublic && !string.IsNullOrEmpty(req.PhotoUrl),
            Notes = req.Notes,
            SubmitterReputation = rep.Score,
            Status = PriceEntryStatus.Active
        };
        _db.PriceEntries.Add(entry);

        // Bump reputation for the act of submitting
        _reputation.ApplySubmissionEvent(rep);
        await _db.SaveChangesAsync();

        // ----- Run detection inline -----
        var history = await _db.PriceEntries
            .Where(p => p.ItemId == itemId
                        && p.PriceEntryId != entry.PriceEntryId
                        && p.Status == PriceEntryStatus.Active
                        && !p.OutlierFlag)
            .OrderByDescending(p => p.ObservedAt)
            .Take(500)
            .Select(p => new PricePoint(
                p.ObservedAt, p.Price, p.IsAdvertisedSale, p.OriginalPrice, p.SubmitterReputation))
            .ToListAsync();

        var saleEvents = await _db.SaleEvents
            .AsNoTracking()
            .ToListAsync();
        var saleEventTuples = saleEvents
            .Select(e => (e.StartDate.ToDateTime(TimeOnly.MinValue), e.EndDate.ToDateTime(TimeOnly.MaxValue)))
            .ToList();

        var candidate = new PricePoint(entry.ObservedAt, entry.Price,
            entry.IsAdvertisedSale, entry.OriginalPrice, entry.SubmitterReputation);
        var result = _detector.Analyze(candidate, history, saleEventTuples);

        // Persist outcome
        if (result.IsOutlier)
        {
            entry.OutlierFlag = true;
            entry.Status = PriceEntryStatus.Pending;   // hidden from analysis until reviewed
        }

        if (result.Verdict is SaleVerdict.Fake or SaleVerdict.Marginal)
        {
            _db.FakeSaleFlags.Add(new FakeSaleFlag
            {
                PriceEntryId = entry.PriceEntryId,
                ItemId = itemId,
                FlagType = result.Verdict == SaleVerdict.Fake ? "FakeSale" : "MarginalDeal",
                Verdict = result.Verdict.ToString(),
                TrueDiscountPct = result.TrueDiscountPercent,
                AdvertisedDiscountPct = result.AdvertisedDiscountPercent,
                Detail = string.Join(" | ", result.Flags)
            });
        }
        await _db.SaveChangesAsync();

        return Ok(new PriceEntryResponse(
            entry.PriceEntryId, entry.ItemId, entry.Price, entry.Currency,
            entry.OriginalPrice, entry.IsAdvertisedSale, entry.SaleLabel,
            entry.ObservedAt, entry.PhotoUrl, entry.Status, result));
    }

    /// <summary>
    /// Optional: upload a photo to be associated with a price entry.
    /// User must explicitly opt in for the photo to be made public.
    /// Returns the public URL the client then sends with the price entry.
    /// </summary>
    [HttpPost("photo")]
    [Authorize]
    [RequestSizeLimit(8_000_000)]    // 8 MB cap
    public async Task<ActionResult<object>> UploadPhoto(long itemId, IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0) return BadRequest(new { message = "Empty file." });
        if (!file.ContentType.StartsWith("image/"))
            return BadRequest(new { message = "Only image uploads are allowed." });

        await using var stream = file.OpenReadStream();
        var url = await _photos.UploadAsync(stream, file.ContentType, file.FileName, ct);
        return Ok(new { url });
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PriceEntryResponse>>> List(
        long itemId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int take = 200)
    {
        take = Math.Clamp(take, 1, 1000);
        var query = _db.PriceEntries
            .Where(p => p.ItemId == itemId && p.Status == PriceEntryStatus.Active && !p.OutlierFlag);
        if (from.HasValue) query = query.Where(p => p.ObservedAt >= from.Value);
        if (to.HasValue)   query = query.Where(p => p.ObservedAt <= to.Value);

        var entries = await query
            .OrderByDescending(p => p.ObservedAt)
            .Take(take)
            .ToListAsync();

        return Ok(entries.Select(e => new PriceEntryResponse(
            e.PriceEntryId, e.ItemId, e.Price, e.Currency, e.OriginalPrice,
            e.IsAdvertisedSale, e.SaleLabel, e.ObservedAt,
            e.PhotoIsPublic ? e.PhotoUrl : null, e.Status, null)));
    }

    private async Task<Source> ResolveSource(SourceDto dto)
    {
        var normalized = dto.RetailerName.Trim().ToLowerInvariant();
        var retailer = await _db.Retailers.FirstOrDefaultAsync(r => r.NormalizedName == normalized);
        if (retailer == null)
        {
            retailer = new Retailer
            {
                Name = dto.RetailerName.Trim(),
                NormalizedName = normalized,
                Domain = dto.Domain
            };
            _db.Retailers.Add(retailer);
            await _db.SaveChangesAsync();
        }

        Source? existing = null;
        if (dto.SourceType == SourceType.Online && !string.IsNullOrEmpty(dto.Url))
        {
            existing = await _db.Sources.FirstOrDefaultAsync(s => s.Url == dto.Url);
        }
        else if (dto.SourceType == SourceType.Physical && dto.Latitude.HasValue && dto.Longitude.HasValue)
        {
            existing = await _db.Sources.FirstOrDefaultAsync(s =>
                s.RetailerId == retailer.RetailerId &&
                s.Latitude  == dto.Latitude &&
                s.Longitude == dto.Longitude);
        }
        if (existing != null) return existing;

        var source = new Source
        {
            RetailerId = retailer.RetailerId,
            SourceType = dto.SourceType,
            Url = dto.Url,
            StoreLabel = dto.StoreLabel,
            AddressLine = dto.AddressLine,
            City = dto.City,
            Region = dto.Region,
            PostalCode = dto.PostalCode,
            Country = dto.Country,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude
        };
        _db.Sources.Add(source);
        await _db.SaveChangesAsync();
        return source;
    }
}
