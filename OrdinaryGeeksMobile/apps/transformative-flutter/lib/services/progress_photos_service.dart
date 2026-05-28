import 'dart:convert';
import 'dart:io';

import 'package:http/http.dart' as http;

import '../models/progress_photo.dart';
import 'api_service.dart';

/// REST client for `/api/tlife/photos`. Mirrors the contract owned by
/// `OrdinaryGeeks.Api.Controllers.TLife.ProgressPhotosController`:
/// presigned PUT for upload, signed GET for read-back.
class ProgressPhotosService {
  ProgressPhotosService._();
  static final ProgressPhotosService instance = ProgressPhotosService._();

  String get _base => ApiService.instance.baseUrl;
  String? get _token => ApiService.instance.auth?.token;

  Uri _u(String path, [Map<String, dynamic>? q]) {
    final base = _base.endsWith('/') ? _base.substring(0, _base.length - 1) : _base;
    final p = path.startsWith('/') ? path : '/$path';
    final qp = q?.map((k, v) => MapEntry(k, v?.toString() ?? ''))
      ?..removeWhere((_, v) => v.isEmpty);
    return Uri.parse('$base$p').replace(
        queryParameters: qp == null || qp.isEmpty ? null : qp);
  }

  Map<String, String> _headers({bool jsonBody = false}) {
    final h = <String, String>{'Accept': 'application/json'};
    if (jsonBody) h['Content-Type'] = 'application/json';
    final t = _token;
    if (t != null) h['Authorization'] = 'Bearer $t';
    return h;
  }

  Future<List<ProgressPhoto>> list({String? pose}) async {
    final r = await http.get(_u('/api/tlife/photos', {
      if (pose != null && pose.isNotEmpty) 'pose': pose,
    }), headers: _headers());
    _expect(r);
    final rows = jsonDecode(r.body) as List<dynamic>;
    return rows
        .map((e) => ProgressPhoto.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<ProgressPhoto> getOne(int id) async {
    final r = await http.get(_u('/api/tlife/photos/$id'), headers: _headers());
    _expect(r);
    return ProgressPhoto.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<CreateUploadUrlResponse> createUploadUrl(
      String contentType, String? extension) async {
    final r = await http.post(_u('/api/tlife/photos/upload-url'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          'contentType': contentType,
          if (extension != null) 'extension': extension,
        }));
    _expect(r);
    return CreateUploadUrlResponse.fromJson(
        jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<ProgressPhoto> confirmUpload(
    int id, {
    int? sizeBytes,
    int? width,
    int? height,
    String? pose,
    double? bodyweightLbs,
    String? notes,
    DateTime? capturedAt,
  }) async {
    final r = await http.post(_u('/api/tlife/photos/$id/confirm'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          if (sizeBytes != null) 'sizeBytes': sizeBytes,
          if (width != null) 'width': width,
          if (height != null) 'height': height,
          if (pose != null) 'pose': pose,
          if (bodyweightLbs != null) 'bodyweightLbs': bodyweightLbs,
          if (notes != null) 'notes': notes,
          if (capturedAt != null) 'capturedAt': capturedAt.toIso8601String(),
        }));
    _expect(r);
    return ProgressPhoto.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<ProgressPhoto> update(
    int id, {
    String? pose,
    double? bodyweightLbs,
    String? notes,
    DateTime? capturedAt,
  }) async {
    final r = await http.patch(_u('/api/tlife/photos/$id'),
        headers: _headers(jsonBody: true),
        body: jsonEncode({
          if (pose != null) 'pose': pose,
          if (bodyweightLbs != null) 'bodyweightLbs': bodyweightLbs,
          if (notes != null) 'notes': notes,
          if (capturedAt != null) 'capturedAt': capturedAt.toIso8601String(),
        }));
    _expect(r);
    return ProgressPhoto.fromJson(jsonDecode(r.body) as Map<String, dynamic>);
  }

  Future<void> delete(int id) async {
    final r = await http.delete(_u('/api/tlife/photos/$id'),
        headers: _headers());
    _expect(r);
  }

  /// End-to-end upload helper: presign, PUT the bytes, confirm. The PUT
  /// goes to R2 directly with the photo's MIME type so the signed URL
  /// signature matches.
  Future<ProgressPhoto> upload(
    File file, {
    String? pose,
    double? bodyweightLbs,
    String? notes,
    DateTime? capturedAt,
  }) async {
    final mime = _guessMime(file.path);
    final ext = _extOf(file.path);
    final presign = await createUploadUrl(mime, ext);

    final put = await http.put(
      Uri.parse(presign.uploadUrl),
      headers: {'Content-Type': mime},
      body: await file.readAsBytes(),
    );
    if (put.statusCode < 200 || put.statusCode >= 300) {
      throw Exception('Photo upload failed: ${put.statusCode} ${put.body}');
    }

    final stat = await file.length();
    return confirmUpload(
      presign.progressPhotoId,
      sizeBytes: stat,
      pose: pose,
      bodyweightLbs: bodyweightLbs,
      notes: notes,
      capturedAt: capturedAt ?? DateTime.now(),
    );
  }

  String _guessMime(String path) {
    final lower = path.toLowerCase();
    if (lower.endsWith('.png')) return 'image/png';
    if (lower.endsWith('.heic') || lower.endsWith('.heif')) return 'image/heic';
    if (lower.endsWith('.webp')) return 'image/webp';
    return 'image/jpeg';
  }

  String? _extOf(String path) {
    final i = path.lastIndexOf('.');
    if (i < 0 || i == path.length - 1) return null;
    return path.substring(i + 1).toLowerCase();
  }

  void _expect(http.Response r) {
    if (r.statusCode >= 200 && r.statusCode < 300) return;
    String message = r.body.isEmpty ? 'HTTP ${r.statusCode}' : r.body;
    try {
      final j = jsonDecode(r.body);
      if (j is Map && j['error'] != null) message = j['error'].toString();
      if (j is Map && j['message'] != null) message = j['message'].toString();
    } catch (_) {}
    throw Exception('${r.statusCode}: $message');
  }
}
