import 'dart:convert';

class NutritionItem {
  final int? serverId;       // null if local-only, set once uploaded
  final String? localId;     // local UUID for items not yet synced
  final int? ownerId;
  final String ownerUsername;
  final String name;
  final String? brand;
  final String? servingSize;
  final double calories;
  final double totalFatG;
  final double saturatedFatG;
  final double transFatG;
  final double cholesterolMg;
  final double sodiumMg;
  final double totalCarbsG;
  final double dietaryFiberG;
  final double totalSugarsG;
  final double addedSugarsG;
  final double proteinG;
  final double vitaminDMcg;
  final double calciumMg;
  final double ironMg;
  final double potassiumMg;
  final String? barcode;
  final String? notes;
  final bool isPublic;
  final bool isAdminApproved;
  final int upVotes;
  final int downVotes;
  final int netScore;
  final int? myVote;
  final DateTime? createdAt;

  NutritionItem({
    this.serverId,
    this.localId,
    this.ownerId,
    this.ownerUsername = '',
    required this.name,
    this.brand,
    this.servingSize,
    this.calories = 0,
    this.totalFatG = 0,
    this.saturatedFatG = 0,
    this.transFatG = 0,
    this.cholesterolMg = 0,
    this.sodiumMg = 0,
    this.totalCarbsG = 0,
    this.dietaryFiberG = 0,
    this.totalSugarsG = 0,
    this.addedSugarsG = 0,
    this.proteinG = 0,
    this.vitaminDMcg = 0,
    this.calciumMg = 0,
    this.ironMg = 0,
    this.potassiumMg = 0,
    this.barcode,
    this.notes,
    this.isPublic = true,
    this.isAdminApproved = false,
    this.upVotes = 0,
    this.downVotes = 0,
    this.netScore = 0,
    this.myVote,
    this.createdAt,
  });

  Map<String, dynamic> toMap() => {
    'serverId': serverId,
    'localId': localId,
    'ownerId': ownerId,
    'ownerUsername': ownerUsername,
    'name': name,
    'brand': brand,
    'servingSize': servingSize,
    'calories': calories,
    'totalFatG': totalFatG,
    'saturatedFatG': saturatedFatG,
    'transFatG': transFatG,
    'cholesterolMg': cholesterolMg,
    'sodiumMg': sodiumMg,
    'totalCarbsG': totalCarbsG,
    'dietaryFiberG': dietaryFiberG,
    'totalSugarsG': totalSugarsG,
    'addedSugarsG': addedSugarsG,
    'proteinG': proteinG,
    'vitaminDMcg': vitaminDMcg,
    'calciumMg': calciumMg,
    'ironMg': ironMg,
    'potassiumMg': potassiumMg,
    'barcode': barcode,
    'notes': notes,
    'isPublic': isPublic ? 1 : 0,
    'isAdminApproved': isAdminApproved ? 1 : 0,
    'upVotes': upVotes,
    'downVotes': downVotes,
    'netScore': netScore,
    'myVote': myVote,
    'createdAt': createdAt?.toIso8601String(),
  };

  factory NutritionItem.fromMap(Map<String, dynamic> m) => NutritionItem(
    serverId: m['serverId'] ?? m['id'],
    localId: m['localId'],
    ownerId: m['ownerId'],
    ownerUsername: m['ownerUsername'] ?? '',
    name: m['name'] ?? '',
    brand: m['brand'],
    servingSize: m['servingSize'],
    calories: (m['calories'] ?? 0).toDouble(),
    totalFatG: (m['totalFatG'] ?? 0).toDouble(),
    saturatedFatG: (m['saturatedFatG'] ?? 0).toDouble(),
    transFatG: (m['transFatG'] ?? 0).toDouble(),
    cholesterolMg: (m['cholesterolMg'] ?? 0).toDouble(),
    sodiumMg: (m['sodiumMg'] ?? 0).toDouble(),
    totalCarbsG: (m['totalCarbsG'] ?? 0).toDouble(),
    dietaryFiberG: (m['dietaryFiberG'] ?? 0).toDouble(),
    totalSugarsG: (m['totalSugarsG'] ?? 0).toDouble(),
    addedSugarsG: (m['addedSugarsG'] ?? 0).toDouble(),
    proteinG: (m['proteinG'] ?? 0).toDouble(),
    vitaminDMcg: (m['vitaminDMcg'] ?? 0).toDouble(),
    calciumMg: (m['calciumMg'] ?? 0).toDouble(),
    ironMg: (m['ironMg'] ?? 0).toDouble(),
    potassiumMg: (m['potassiumMg'] ?? 0).toDouble(),
    barcode: m['barcode'],
    notes: m['notes'],
    isPublic: m['isPublic'] == true || m['isPublic'] == 1,
    isAdminApproved: m['isAdminApproved'] == true || m['isAdminApproved'] == 1,
    upVotes: m['upVotes'] ?? 0,
    downVotes: m['downVotes'] ?? 0,
    netScore: m['netScore'] ?? 0,
    myVote: m['myVote'],
    createdAt: m['createdAt'] != null ? DateTime.tryParse(m['createdAt']) : null,
  );

  /// JSON for sending to the API (create/update payload)
  Map<String, dynamic> toApiJson() => {
    'name': name,
    'brand': brand,
    'servingSize': servingSize,
    'calories': calories,
    'totalFatG': totalFatG,
    'saturatedFatG': saturatedFatG,
    'transFatG': transFatG,
    'cholesterolMg': cholesterolMg,
    'sodiumMg': sodiumMg,
    'totalCarbsG': totalCarbsG,
    'dietaryFiberG': dietaryFiberG,
    'totalSugarsG': totalSugarsG,
    'addedSugarsG': addedSugarsG,
    'proteinG': proteinG,
    'vitaminDMcg': vitaminDMcg,
    'calciumMg': calciumMg,
    'ironMg': ironMg,
    'potassiumMg': potassiumMg,
    'barcode': barcode,
    'notes': notes,
    'isPublic': isPublic,
  };

  String toJson() => jsonEncode(toMap());
  factory NutritionItem.fromJson(String s) =>
      NutritionItem.fromMap(jsonDecode(s));
}

class UserListSummary {
  final int userId;
  final String username;
  final int itemCount;
  final double averageRating;
  final int totalVotes;
  final DateTime memberSince;

  UserListSummary({
    required this.userId,
    required this.username,
    required this.itemCount,
    required this.averageRating,
    required this.totalVotes,
    required this.memberSince,
  });

  factory UserListSummary.fromMap(Map<String, dynamic> m) => UserListSummary(
    userId: m['userId'],
    username: m['username'] ?? '',
    itemCount: m['itemCount'] ?? 0,
    averageRating: (m['averageRating'] ?? 0).toDouble(),
    totalVotes: m['totalVotes'] ?? 0,
    memberSince: DateTime.tryParse(m['memberSince'] ?? '') ?? DateTime.now(),
  );
}

/// Auth state stored after a successful login/register.
///
/// <p>Tolerates two server response shapes:</p>
/// <ul>
///   <li><strong>Legacy wardrobe</strong>:
///   <code>{ userId: int, username, token, isAdmin }</code> — what the
///   standalone wardrobe backend returned.</li>
///   <li><strong>Unified Identity</strong>:
///   <code>{ accessToken, expiresAt, user: { id, email, displayName,
///   roles }, profiles }</code> — what the consolidated
///   <code>OrdinaryGeeksBackend</code> <code>/api/auth/login</code>
///   endpoint returns.</li>
/// </ul>
///
/// <p>Compatibility-breaking change: <code>userId</code> is now
/// <code>String</code> (was <code>int</code>) because Identity user-ids
/// are GUID strings. No app-side consumer of <code>session.userId</code>
/// existed at the time of this change — <code>UserListSummary.userId</code>
/// (an unrelated int from <code>/nutrition/users</code>) is the only
/// thing the app reads as an int, and that comes from a different
/// endpoint. <code>username</code> falls back to <code>displayName</code>
/// or <code>email</code> from the unified shape.</p>
class AuthSession {
  final String userId;
  final String username;
  final String token;
  final bool isAdmin;
  /// UTC expiry when known. Legacy responses didn't carry one, so this
  /// stays nullable. The app doesn't currently expire sessions client-side;
  /// callers that want to should compare against [DateTime.now().toUtc()].
  final DateTime? expiresAt;

  AuthSession({
    required this.userId,
    required this.username,
    required this.token,
    this.isAdmin = false,
    this.expiresAt,
  });

  Map<String, dynamic> toMap() => {
    'userId': userId,
    'username': username,
    'token': token,
    'isAdmin': isAdmin,
    if (expiresAt != null) 'expiresAt': expiresAt!.toUtc().toIso8601String(),
  };

  factory AuthSession.fromMap(Map<String, dynamic> m) {
    // Token: legacy `token`, unified `accessToken`.
    final token = (m['token'] ?? m['accessToken']) as String;

    // User identity: legacy flat `userId`/`username`/`isAdmin` vs unified
    // nested `user.id` / `user.displayName` / `user.roles`.
    final userMap = m['user'] as Map<String, dynamic>?;
    final rawId = m['userId'] ?? userMap?['id'];
    final userId = rawId == null ? '' : rawId.toString();

    final String username;
    if (m['username'] is String) {
      username = m['username'] as String;
    } else if (userMap?['displayName'] is String) {
      username = userMap!['displayName'] as String;
    } else if (userMap?['email'] is String) {
      username = userMap!['email'] as String;
    } else {
      username = '';
    }

    final bool isAdmin;
    if (m['isAdmin'] is bool) {
      isAdmin = m['isAdmin'] as bool;
    } else if (userMap?['roles'] is List) {
      isAdmin = (userMap!['roles'] as List).contains('Admin');
    } else {
      isAdmin = false;
    }

    final DateTime? expiresAt = m['expiresAt'] is String
        ? DateTime.tryParse(m['expiresAt'] as String)?.toUtc()
        : null;

    return AuthSession(
      userId: userId,
      username: username,
      token: token,
      isAdmin: isAdmin,
      expiresAt: expiresAt,
    );
  }

  String toJson() => jsonEncode(toMap());
  factory AuthSession.fromJson(String s) =>
      AuthSession.fromMap(jsonDecode(s));
}
