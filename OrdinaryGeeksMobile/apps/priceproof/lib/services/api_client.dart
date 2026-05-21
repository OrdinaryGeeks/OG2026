import 'dart:convert';
import 'dart:io';
import 'package:http/http.dart' as http;
import '../models/models.dart';
import '../models/watchlist_models.dart';
import 'api_config.dart';
import 'auth_service.dart';

class ApiClient {
  final AuthService auth;
  ApiClient(this.auth);

  Map<String, String> get _headers {
    final headers = <String, String>{'Content-Type': 'application/json'};
    if (auth.token != null) headers['Authorization'] = 'Bearer ${auth.token}';
    return headers;
  }

  Future<List<ItemResponse>> searchItems({String? q, String? barcode}) async {
    final uri = Uri.parse('${ApiConfig.baseUrl}/api/priceproof/items/search')
        .replace(queryParameters: {
      if (q != null && q.isNotEmpty) 'q': q,
      if (barcode != null && barcode.isNotEmpty) 'barcode': barcode,
    });
    final res = await http.get(uri, headers: _headers);
    _ensureOk(res);
    final list = jsonDecode(res.body) as List;
    return list.map((j) => ItemResponse.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<ItemResponse> createItem(CreateItemRequest req) async {
    final res = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/priceproof/items'),
      headers: _headers,
      body: jsonEncode(req.toJson()),
    );
    _ensureOk(res);
    return ItemResponse.fromJson(jsonDecode(res.body));
  }

  Future<PriceEntryResponse> submitPrice(int itemId, CreatePriceEntryRequest req) async {
    final res = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/items/$itemId/prices'),
      headers: _headers,
      body: jsonEncode(req.toJson()),
    );
    _ensureOk(res);
    return PriceEntryResponse.fromJson(jsonDecode(res.body));
  }

  Future<String> uploadPhoto(int itemId, File file) async {
    final uri = Uri.parse('${ApiConfig.baseUrl}/api/items/$itemId/prices/photo');
    final req = http.MultipartRequest('POST', uri)
      ..headers['Authorization'] = 'Bearer ${auth.token}'
      ..files.add(await http.MultipartFile.fromPath('file', file.path));
    final streamed = await req.send();
    final res = await http.Response.fromStream(streamed);
    _ensureOk(res);
    final body = jsonDecode(res.body) as Map<String, dynamic>;
    return body['url'] as String;
  }

  // ----- Watchlist -----
  Future<List<WatchlistEntry>> getWatchlist() async {
    final res = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/priceproof/watchlist'),
      headers: _headers,
    );
    _ensureOk(res);
    final list = jsonDecode(res.body) as List;
    return list.map((j) => WatchlistEntry.fromJson(j as Map<String, dynamic>)).toList();
  }

  Future<int> addToWatchlist({
    required int itemId,
    double? targetPrice,
    bool alertOnAnyRealLow = true,
    bool alertOnGenuineDeal = true,
    bool alertOnFakeSale = false,
  }) async {
    final res = await http.post(
      Uri.parse('${ApiConfig.baseUrl}/api/priceproof/watchlist'),
      headers: _headers,
      body: jsonEncode({
        'itemId': itemId,
        'targetPrice': targetPrice,
        'alertOnAnyRealLow': alertOnAnyRealLow,
        'alertOnGenuineDeal': alertOnGenuineDeal,
        'alertOnFakeSale': alertOnFakeSale,
      }),
    );
    _ensureOk(res);
    final body = jsonDecode(res.body) as Map<String, dynamic>;
    return body['watchlistId'] as int;
  }

  Future<void> removeFromWatchlist(int watchlistId) async {
    final res = await http.delete(
      Uri.parse('${ApiConfig.baseUrl}/api/priceproof/watchlist/$watchlistId'),
      headers: _headers,
    );
    _ensureOk(res);
  }

  // ----- Notifications -----
  Future<List<NotificationItem>> getNotifications({int take = 50}) async {
    final res = await http.get(
      Uri.parse('${ApiConfig.baseUrl}/api/priceproof/notifications?take=$take'),
      headers: _headers,
    );
    _ensureOk(res);
    final list = jsonDecode(res.body) as List;
    return list.map((j) => NotificationItem.fromJson(j as Map<String, dynamic>)).toList();
  }

  void _ensureOk(http.Response res) {
    if (res.statusCode >= 200 && res.statusCode < 300) return;
    String message = 'HTTP ${res.statusCode}';
    try {
      final body = jsonDecode(res.body);
      if (body is Map && body['message'] != null) message = body['message'];
    } catch (_) {}
    throw Exception(message);
  }
}
