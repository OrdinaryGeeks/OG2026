// Shared between client_app and vendor_app.
// DTOs received from the .NET API.

enum SubStatus { pending, approved, declined }

enum BookingStatus { pending, confirmed, declined, cancelled }

SubStatus _parseSubStatus(String s) => switch (s) {
      'approved' => SubStatus.approved,
      'declined' => SubStatus.declined,
      _ => SubStatus.pending,
    };

BookingStatus _parseBookingStatus(String s) => switch (s) {
      'confirmed' => BookingStatus.confirmed,
      'declined' => BookingStatus.declined,
      'cancelled' => BookingStatus.cancelled,
      _ => BookingStatus.pending,
    };

// ──────────────────────────────────────────────────────────────
class Service {
  final String id;
  final String name;
  final int durationMinutes;
  final int priceCents;
  final int sortOrder;
  final bool isActive;
  final int? slotMinutesOverride;

  const Service({
    required this.id,
    required this.name,
    required this.durationMinutes,
    required this.priceCents,
    required this.sortOrder,
    required this.isActive,
    this.slotMinutesOverride,
  });

  factory Service.fromJson(Map<String, dynamic> j) => Service(
        id: j['id'] as String,
        name: j['name'] as String,
        durationMinutes: j['durationMinutes'] as int,
        priceCents: j['priceCents'] as int,
        sortOrder: j['sortOrder'] as int,
        isActive: j['isActive'] as bool,
        slotMinutesOverride: j['slotMinutesOverride'] as int?,
      );

  int get priceDollars => priceCents ~/ 100;
}

// ──────────────────────────────────────────────────────────────
class Vendor {
  final String id;
  final String name;
  final String handle;
  final String craft;
  final String location;
  final String bio;
  final String iconKey;
  final String paletteBg;
  final String paletteAccent;
  final double rating;
  final int reviewCount;
  final bool requiresApproval;
  final String timeZoneId;
  final int bufferMinutes;
  final int waitlist;
  final List<Service> services;

  const Vendor({
    required this.id,
    required this.name,
    required this.handle,
    required this.craft,
    required this.location,
    required this.bio,
    required this.iconKey,
    required this.paletteBg,
    required this.paletteAccent,
    required this.rating,
    required this.reviewCount,
    required this.requiresApproval,
    required this.timeZoneId,
    required this.bufferMinutes,
    required this.waitlist,
    required this.services,
  });

  factory Vendor.fromJson(Map<String, dynamic> j) => Vendor(
        id: j['id'] as String,
        name: j['name'] as String,
        handle: j['handle'] as String,
        craft: j['craft'] as String,
        location: j['location'] as String,
        bio: (j['bio'] ?? '') as String,
        iconKey: j['iconKey'] as String,
        paletteBg: j['paletteBg'] as String,
        paletteAccent: j['paletteAccent'] as String,
        rating: (j['rating'] as num).toDouble(),
        reviewCount: j['reviewCount'] as int,
        requiresApproval: j['requiresApproval'] as bool,
        timeZoneId: (j['timeZoneId'] ?? 'UTC') as String,
        bufferMinutes: (j['bufferMinutes'] ?? 0) as int,
        waitlist: (j['waitlist'] ?? 0) as int,
        services: ((j['services'] ?? []) as List)
            .map((s) => Service.fromJson(s as Map<String, dynamic>))
            .toList(),
      );
}

// ──────────────────────────────────────────────────────────────
class Subscription {
  final String id;
  final String clientId;
  final String vendorId;
  final String clientName;
  final SubStatus status;
  final DateTime createdAt;
  final DateTime? decidedAt;

  const Subscription({
    required this.id,
    required this.clientId,
    required this.vendorId,
    required this.clientName,
    required this.status,
    required this.createdAt,
    required this.decidedAt,
  });

  factory Subscription.fromJson(Map<String, dynamic> j) => Subscription(
        id: j['id'] as String,
        clientId: j['clientId'] as String,
        vendorId: j['vendorId'] as String,
        clientName: (j['clientName'] ?? '') as String,
        status: _parseSubStatus(j['status'] as String),
        createdAt: DateTime.parse(j['createdAt'] as String).toUtc(),
        decidedAt: j['decidedAt'] == null
            ? null
            : DateTime.parse(j['decidedAt'] as String).toUtc(),
      );
}

// ──────────────────────────────────────────────────────────────
class Booking {
  final String id;
  final String clientId;
  final String vendorId;
  final String serviceId;
  final String clientName;
  final String vendorName;
  final String serviceName;
  final DateTime startsAt;
  final DateTime endsAt;
  final BookingStatus status;
  final String? clientNote;
  final String? vendorNote;
  final DateTime createdAt;
  final DateTime? decidedAt;

  const Booking({
    required this.id,
    required this.clientId,
    required this.vendorId,
    required this.serviceId,
    required this.clientName,
    required this.vendorName,
    required this.serviceName,
    required this.startsAt,
    required this.endsAt,
    required this.status,
    required this.clientNote,
    required this.vendorNote,
    required this.createdAt,
    required this.decidedAt,
  });

  factory Booking.fromJson(Map<String, dynamic> j) => Booking(
        id: j['id'] as String,
        clientId: j['clientId'] as String,
        vendorId: j['vendorId'] as String,
        serviceId: j['serviceId'] as String,
        clientName: (j['clientName'] ?? '') as String,
        vendorName: (j['vendorName'] ?? '') as String,
        serviceName: (j['serviceName'] ?? '') as String,
        startsAt: DateTime.parse(j['startsAt'] as String).toUtc(),
        endsAt: DateTime.parse(j['endsAt'] as String).toUtc(),
        status: _parseBookingStatus(j['status'] as String),
        clientNote: j['clientNote'] as String?,
        vendorNote: j['vendorNote'] as String?,
        createdAt: DateTime.parse(j['createdAt'] as String).toUtc(),
        decidedAt: j['decidedAt'] == null
            ? null
            : DateTime.parse(j['decidedAt'] as String).toUtc(),
      );
}

// ──────────────────────────────────────────────────────────────
// Auth
//
// Tolerant of two server response shapes:
//   * Legacy Atelier: { user: { ..., role: 'client'|'vendor'|'admin' }, accessToken, refreshToken, ... }
//   * Unified Identity: { user: { ..., roles: ['Admin', ...] }, profiles: { atelier: { vendorId: '...' } }, accessToken, expiresAt, ... }
//
// During the migration, both responses may show up depending on which
// endpoint the app's AuthService currently calls. The model derives a
// canonical [role] + [isVendor] from whichever shape arrived.
class AuthUser {
  final String id;
  final String email;
  final String displayName;
  /// Canonical role string: client | vendor | admin. Derived from either the
  /// legacy [role] field on the server's user object, or from the Identity
  /// roles list + presence of a vendor profile.
  final String role;
  /// Identity roles list when present (unified backend), empty otherwise.
  final List<String> roles;
  /// Atelier vendor id when the user owns a vendor profile, null otherwise.
  /// Sourced from `profiles.atelier.vendorId` on the unified backend.
  final String? vendorId;

  const AuthUser({
    required this.id,
    required this.email,
    required this.displayName,
    required this.role,
    this.roles = const [],
    this.vendorId,
  });

  /// Constructs an AuthUser from the user sub-object plus the response's
  /// top-level profiles map (if present). Pass [profiles] when calling from
  /// the unified Identity flow; legacy clients can pass null.
  factory AuthUser.fromJson(
    Map<String, dynamic> j, {
    Map<String, dynamic>? profiles,
  }) {
    final rolesList = (j['roles'] as List?)
            ?.map((r) => r.toString())
            .toList(growable: false) ??
        const <String>[];
    final atelier = (profiles?['atelier'] as Map<String, dynamic>?);
    final vId = atelier?['vendorId'] as String?;

    // Canonical role precedence: explicit legacy 'role' wins, then
    // Admin-in-roles, then vendorId-present, then default 'client'.
    final String canonical;
    if (j['role'] is String) {
      canonical = j['role'] as String;
    } else if (rolesList.contains('Admin')) {
      canonical = 'admin';
    } else if (vId != null) {
      canonical = 'vendor';
    } else {
      canonical = 'client';
    }

    return AuthUser(
      id: j['id'] as String,
      email: j['email'] as String,
      displayName: j['displayName'] as String,
      role: canonical,
      roles: rolesList,
      vendorId: vId,
    );
  }

  bool get isVendor =>
      role == 'vendor' || role == 'admin' ||
      roles.contains('Admin') ||
      vendorId != null;
}

class AuthResult {
  final AuthUser user;
  final String accessToken;
  final DateTime accessExpiresAt;
  /// Refresh token from the legacy Atelier endpoint; empty string when the
  /// unified Identity flow is in use (which doesn't return one in the body).
  final String refreshToken;
  /// Mirrors accessExpiresAt when the legacy refresh path isn't in play.
  final DateTime refreshExpiresAt;
  const AuthResult({
    required this.user,
    required this.accessToken,
    required this.accessExpiresAt,
    required this.refreshToken,
    required this.refreshExpiresAt,
  });
  factory AuthResult.fromJson(Map<String, dynamic> j) {
    // Unified Identity uses `expiresAt`; legacy Atelier uses `accessExpiresAt`.
    final accessExp = DateTime.parse(
      (j['accessExpiresAt'] ?? j['expiresAt']) as String,
    ).toUtc();
    final refresh = (j['refreshToken'] as String?) ?? '';
    final refreshExp = j['refreshExpiresAt'] is String
        ? DateTime.parse(j['refreshExpiresAt'] as String).toUtc()
        : accessExp;
    final profiles = j['profiles'] as Map<String, dynamic>?;
    return AuthResult(
      user: AuthUser.fromJson(
        j['user'] as Map<String, dynamic>,
        profiles: profiles,
      ),
      accessToken: j['accessToken'] as String,
      accessExpiresAt: accessExp,
      refreshToken: refresh,
      refreshExpiresAt: refreshExp,
    );
  }
}

// ──────────────────────────────────────────────────────────────
// Availability
class AvailabilityDay {
  final DateTime date;       // local date (year/month/day only)
  final List<DateTime> slots; // UTC slot starts

  const AvailabilityDay({required this.date, required this.slots});

  factory AvailabilityDay.fromJson(Map<String, dynamic> j) => AvailabilityDay(
        date: DateTime.parse(j['date'] as String),
        slots: ((j['slots'] as List?) ?? const [])
            .map((s) => DateTime.parse(s as String).toUtc())
            .toList(),
      );
}

// ──────────────────────────────────────────────────────────────
// Vendor schedule
class ScheduleRule {
  final String id;
  final int dayOfWeek;     // 0=Sun .. 6=Sat
  final int startMinute;
  final int endMinute;
  final int slotMinutes;
  const ScheduleRule({
    required this.id,
    required this.dayOfWeek,
    required this.startMinute,
    required this.endMinute,
    required this.slotMinutes,
  });
  factory ScheduleRule.fromJson(Map<String, dynamic> j) => ScheduleRule(
        id: j['id'] as String,
        dayOfWeek: j['dayOfWeek'] as int,
        startMinute: j['startMinute'] as int,
        endMinute: j['endMinute'] as int,
        slotMinutes: j['slotMinutes'] as int,
      );

  String get dayName => const [
        'Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'
      ][dayOfWeek];

  String formatRange() {
    String mm(int m) {
      final h = (m ~/ 60).toString().padLeft(2, '0');
      final mn = (m % 60).toString().padLeft(2, '0');
      return '$h:$mn';
    }
    return '${mm(startMinute)} – ${mm(endMinute)}';
  }
}

class TimeOff {
  final String id;
  final DateTime startsAt; // UTC
  final DateTime endsAt;   // UTC
  final String? reason;
  const TimeOff({
    required this.id,
    required this.startsAt,
    required this.endsAt,
    this.reason,
  });
  factory TimeOff.fromJson(Map<String, dynamic> j) => TimeOff(
        id: j['id'] as String,
        startsAt: DateTime.parse(j['startsAt'] as String).toUtc(),
        endsAt: DateTime.parse(j['endsAt'] as String).toUtc(),
        reason: j['reason'] as String?,
      );
}

// ──────────────────────────────────────────────────────────────
// Reviews
class Review {
  final String id;
  final String bookingId;
  final String vendorId;
  final String clientId;
  final String clientName;
  final int rating;          // 1..5
  final String? body;
  final DateTime createdAt;  // UTC
  final DateTime? editedAt;

  const Review({
    required this.id,
    required this.bookingId,
    required this.vendorId,
    required this.clientId,
    required this.clientName,
    required this.rating,
    required this.body,
    required this.createdAt,
    required this.editedAt,
  });

  factory Review.fromJson(Map<String, dynamic> j) => Review(
        id: j['id'] as String,
        bookingId: j['bookingId'] as String,
        vendorId: j['vendorId'] as String,
        clientId: j['clientId'] as String,
        clientName: (j['clientName'] ?? '') as String,
        rating: j['rating'] as int,
        body: j['body'] as String?,
        createdAt: DateTime.parse(j['createdAt'] as String).toUtc(),
        editedAt: j['editedAt'] == null
            ? null
            : DateTime.parse(j['editedAt'] as String).toUtc(),
      );
}

class VendorRatingSummary {
  final double average;
  final int count;
  const VendorRatingSummary({required this.average, required this.count});
  factory VendorRatingSummary.fromJson(Map<String, dynamic> j) =>
      VendorRatingSummary(
        average: (j['average'] as num).toDouble(),
        count: j['count'] as int,
      );
}

class CalendarFeed {
  final String url;
  final String path;
  const CalendarFeed({required this.url, required this.path});
  factory CalendarFeed.fromJson(Map<String, dynamic> j) => CalendarFeed(
        url: j['url'] as String,
        path: j['path'] as String,
      );
}
