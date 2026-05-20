class WatchlistEntry {
  final int watchlistId;
  final int itemId;
  final String slug;
  final String name;
  final String? brand;
  final String? image;
  final double? targetPrice;
  final bool alertOnAnyRealLow;
  final bool alertOnGenuineDeal;
  final bool alertOnFakeSale;
  final double? currentLowest;
  final double? median90;
  final DateTime? lastAlertedAt;

  WatchlistEntry({
    required this.watchlistId,
    required this.itemId,
    required this.slug,
    required this.name,
    this.brand,
    this.image,
    this.targetPrice,
    required this.alertOnAnyRealLow,
    required this.alertOnGenuineDeal,
    required this.alertOnFakeSale,
    this.currentLowest,
    this.median90,
    this.lastAlertedAt,
  });

  factory WatchlistEntry.fromJson(Map<String, dynamic> j) => WatchlistEntry(
        watchlistId: j['watchlistId'] as int,
        itemId: j['itemId'] as int,
        slug: j['slug'] as String,
        name: j['name'] as String,
        brand: j['brand'] as String?,
        image: j['image'] as String?,
        targetPrice: (j['targetPrice'] as num?)?.toDouble(),
        alertOnAnyRealLow: j['alertOnAnyRealLow'] == true,
        alertOnGenuineDeal: j['alertOnGenuineDeal'] == true,
        alertOnFakeSale: j['alertOnFakeSale'] == true,
        currentLowest: (j['currentLowest'] as num?)?.toDouble(),
        median90: (j['median90'] as num?)?.toDouble(),
        lastAlertedAt: j['lastAlertedAt'] != null ? DateTime.tryParse(j['lastAlertedAt']) : null,
      );
}

class NotificationItem {
  final int notificationId;
  final String eventType;
  final String title;
  final String body;
  final String? deepLinkSlug;
  final int? itemId;
  final DateTime sentAt;

  NotificationItem({
    required this.notificationId,
    required this.eventType,
    required this.title,
    required this.body,
    required this.sentAt,
    this.deepLinkSlug,
    this.itemId,
  });

  factory NotificationItem.fromJson(Map<String, dynamic> j) => NotificationItem(
        notificationId: j['notificationId'] as int,
        eventType: j['eventType'] as String,
        title: j['title'] as String,
        body: j['body'] as String,
        deepLinkSlug: j['deepLinkSlug'] as String?,
        itemId: j['itemId'] as int?,
        sentAt: DateTime.parse(j['sentAt'] as String),
      );
}
