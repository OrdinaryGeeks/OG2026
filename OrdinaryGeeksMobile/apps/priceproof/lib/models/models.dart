enum SourceType { online, physical }

class SourceDto {
  final String retailerName;
  final String? domain;
  final SourceType sourceType;
  final String? url;
  final String? storeLabel;
  final String? city, region, postalCode, country, addressLine;
  final double? latitude, longitude;

  SourceDto({
    required this.retailerName,
    required this.sourceType,
    this.domain,
    this.url,
    this.storeLabel,
    this.city,
    this.region,
    this.postalCode,
    this.country,
    this.addressLine,
    this.latitude,
    this.longitude,
  });

  Map<String, dynamic> toJson() => {
        'retailerName': retailerName,
        'domain': domain,
        'sourceType': sourceType == SourceType.online ? 1 : 2,
        'url': url,
        'storeLabel': storeLabel,
        'addressLine': addressLine,
        'city': city,
        'region': region,
        'postalCode': postalCode,
        'country': country,
        'latitude': latitude,
        'longitude': longitude,
      };
}

class CreateItemRequest {
  final String canonicalName;
  final String? brand, category, barcode, sku, description, defaultImageUrl;
  final bool isPublic;

  CreateItemRequest({
    required this.canonicalName,
    this.brand,
    this.category,
    this.barcode,
    this.sku,
    this.description,
    this.defaultImageUrl,
    this.isPublic = true,
  });

  Map<String, dynamic> toJson() => {
        'canonicalName': canonicalName,
        'brand': brand,
        'category': category,
        'barcode': barcode,
        'sku': sku,
        'description': description,
        'defaultImageUrl': defaultImageUrl,
        'isPublic': isPublic,
      };
}

class ItemResponse {
  final int itemId;
  final String slug;
  final String canonicalName;
  final String? brand, category, barcode, sku, description, defaultImageUrl;

  ItemResponse({
    required this.itemId,
    required this.slug,
    required this.canonicalName,
    this.brand,
    this.category,
    this.barcode,
    this.sku,
    this.description,
    this.defaultImageUrl,
  });

  factory ItemResponse.fromJson(Map<String, dynamic> j) => ItemResponse(
        itemId: j['itemId'] as int,
        slug: j['slug'] as String,
        canonicalName: j['canonicalName'] as String,
        brand: j['brand'] as String?,
        category: j['category'] as String?,
        barcode: j['barcode'] as String?,
        sku: j['sku'] as String?,
        description: j['description'] as String?,
        defaultImageUrl: j['defaultImageUrl'] as String?,
      );
}

class CreatePriceEntryRequest {
  final double price;
  final String? currency;
  final double? originalPrice;
  final bool isAdvertisedSale;
  final String? saleLabel;
  final bool? inStock;
  final DateTime observedAt;
  final String? localPhotoRef;
  final String? photoUrl;
  final bool photoIsPublic;
  final String? notes;
  final SourceDto source;

  CreatePriceEntryRequest({
    required this.price,
    required this.observedAt,
    required this.source,
    this.currency,
    this.originalPrice,
    this.isAdvertisedSale = false,
    this.saleLabel,
    this.inStock,
    this.localPhotoRef,
    this.photoUrl,
    this.photoIsPublic = false,
    this.notes,
  });

  Map<String, dynamic> toJson() => {
        'price': price,
        'currency': currency ?? 'USD',
        'originalPrice': originalPrice,
        'isAdvertisedSale': isAdvertisedSale,
        'saleLabel': saleLabel,
        'inStock': inStock,
        'observedAt': observedAt.toUtc().toIso8601String(),
        'localPhotoRef': localPhotoRef,
        'photoUrl': photoUrl,
        'photoIsPublic': photoIsPublic,
        'notes': notes,
        'source': source.toJson(),
      };
}

enum SaleVerdict { genuine, marginal, fake, insufficient }

class DetectionResult {
  final SaleVerdict verdict;
  final double? trueDiscountPercent;
  final double? advertisedDiscountPercent;
  final List<String> flags;
  final String headline;
  final bool isOutlier;

  DetectionResult({
    required this.verdict,
    required this.trueDiscountPercent,
    required this.advertisedDiscountPercent,
    required this.flags,
    required this.headline,
    required this.isOutlier,
  });

  factory DetectionResult.fromJson(Map<String, dynamic> j) {
    final raw = (j['verdict'] ?? '').toString().toLowerCase();
    final verdict = SaleVerdict.values.firstWhere(
      (v) => v.name == raw,
      orElse: () => SaleVerdict.insufficient,
    );
    return DetectionResult(
      verdict: verdict,
      trueDiscountPercent: (j['trueDiscountPercent'] as num?)?.toDouble(),
      advertisedDiscountPercent: (j['advertisedDiscountPercent'] as num?)?.toDouble(),
      flags: ((j['flags'] as List?) ?? []).map((e) => e.toString()).toList(),
      headline: (j['headline'] ?? '').toString(),
      isOutlier: j['isOutlier'] == true,
    );
  }
}

class PriceEntryResponse {
  final int priceEntryId;
  final int itemId;
  final double price;
  final String currency;
  final double? originalPrice;
  final bool isAdvertisedSale;
  final DateTime observedAt;
  final String? photoUrl;
  final DetectionResult? detection;

  PriceEntryResponse({
    required this.priceEntryId,
    required this.itemId,
    required this.price,
    required this.currency,
    required this.observedAt,
    this.originalPrice,
    this.isAdvertisedSale = false,
    this.photoUrl,
    this.detection,
  });

  factory PriceEntryResponse.fromJson(Map<String, dynamic> j) => PriceEntryResponse(
        priceEntryId: j['priceEntryId'] as int,
        itemId: j['itemId'] as int,
        price: (j['price'] as num).toDouble(),
        currency: j['currency'] ?? 'USD',
        originalPrice: (j['originalPrice'] as num?)?.toDouble(),
        isAdvertisedSale: j['isAdvertisedSale'] == true,
        observedAt: DateTime.parse(j['observedAt'] as String),
        photoUrl: j['photoUrl'] as String?,
        detection: j['detection'] == null
            ? null
            : DetectionResult.fromJson(j['detection'] as Map<String, dynamic>),
      );
}
