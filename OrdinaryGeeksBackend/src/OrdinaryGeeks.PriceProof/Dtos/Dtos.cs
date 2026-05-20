using OrdinaryGeeks.PriceProof.Detection;
using OrdinaryGeeks.PriceProof.Domain;

namespace OrdinaryGeeks.PriceProof.Dtos;

// ---------- Auth ----------
public record RegisterRequest(string Email, string Password, string DisplayName);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string AccessToken, DateTime ExpiresAt, string UserId, string DisplayName);

// ---------- Items ----------
public record CreateItemRequest(
    string CanonicalName,
    string? Brand,
    string? Category,
    string? Barcode,
    string? Sku,
    string? Description,
    string? DefaultImageUrl,
    bool IsPublic
);

public record ItemResponse(
    long ItemId,
    string Slug,
    string CanonicalName,
    string? Brand,
    string? Category,
    string? Barcode,
    string? Sku,
    string? Description,
    string? DefaultImageUrl,
    bool IsPublic,
    DateTime CreatedAt
);

// ---------- Sources ----------
public record SourceDto(
    string RetailerName,
    string? Domain,
    SourceType SourceType,
    string? Url,
    string? StoreLabel,
    string? AddressLine,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    decimal? Latitude,
    decimal? Longitude
);

// ---------- Price Entries ----------
public record CreatePriceEntryRequest(
    decimal Price,
    string? Currency,
    decimal? OriginalPrice,
    bool IsAdvertisedSale,
    string? SaleLabel,
    bool? InStock,
    DateTime ObservedAt,
    string? LocalPhotoRef,    // device-side ID
    string? PhotoUrl,          // populated only if user already uploaded
    bool PhotoIsPublic,
    string? Notes,
    SourceDto Source
);

public record PriceEntryResponse(
    long PriceEntryId,
    long ItemId,
    decimal Price,
    string Currency,
    decimal? OriginalPrice,
    bool IsAdvertisedSale,
    string? SaleLabel,
    DateTime ObservedAt,
    string? PhotoUrl,
    PriceEntryStatus Status,
    DetectionResult? Detection
);

// ---------- Reports ----------
public record CreateReportRequest(string Reason, string? Detail);
