import 'dart:convert';
import 'dart:typed_data';
import 'package:http/http.dart' as http;
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../models/document.dart';

class DocumentsApi {
  DocumentsApi({required this.auth, http.Client? client})
      : _http = client ?? http.Client();

  final AuthClient auth;
  final http.Client _http;

  Future<List<DocumentSummary>> list() async {
    final data = await auth.api.get('/api/important-docs') as List<dynamic>;
    return data
        .map((j) => DocumentSummary.fromJson(j as Map<String, dynamic>))
        .toList();
  }

  Future<DocumentSummary> upload({
    required Uint8List bytes,
    required String fileName,
    required String contentType,
    required String description,
    String? password,
  }) async {
    final session = auth.current;
    if (session == null) {
      throw Exception('Not signed in.');
    }
    final uri = Uri.parse('${auth.baseUrl}/api/important-docs');
    final req = http.MultipartRequest('POST', uri)
      ..headers['Authorization'] = 'Bearer ${session.accessToken}'
      ..fields['description'] = description
      ..fields['fileName'] = fileName;
    if (password != null && password.isNotEmpty) {
      req.fields['password'] = password;
    }
    req.files.add(http.MultipartFile.fromBytes(
      'file',
      bytes,
      filename: fileName,
    ));
    final streamed = await _http.send(req);
    final res = await http.Response.fromStream(streamed);
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Upload failed: ${res.statusCode} ${res.body}');
    }
    return DocumentSummary.fromJson(
        jsonDecode(res.body) as Map<String, dynamic>);
  }

  /// Downloads decrypted bytes for a document. Throws on wrong password —
  /// caller should catch and re-prompt.
  Future<DocumentContent> downloadContent(int id, {String? password}) async {
    final session = auth.current;
    if (session == null) {
      throw Exception('Not signed in.');
    }
    final uri = Uri.parse('${auth.baseUrl}/api/important-docs/$id/content');
    final res = await _http.post(
      uri,
      headers: {
        'Authorization': 'Bearer ${session.accessToken}',
        'Content-Type': 'application/json',
      },
      body: jsonEncode({if (password != null) 'password': password}),
    );
    if (res.statusCode == 401) {
      throw WrongPasswordException();
    }
    if (res.statusCode < 200 || res.statusCode >= 300) {
      throw Exception('Download failed: ${res.statusCode} ${res.body}');
    }
    return DocumentContent(
      bytes: res.bodyBytes,
      contentType: res.headers['content-type'] ?? 'application/octet-stream',
    );
  }

  Future<bool> verifyPassword(int id, String? password) async {
    final session = auth.current;
    if (session == null) return false;
    final uri = Uri.parse('${auth.baseUrl}/api/important-docs/$id/unlock');
    final res = await _http.post(
      uri,
      headers: {
        'Authorization': 'Bearer ${session.accessToken}',
        'Content-Type': 'application/json',
      },
      body: jsonEncode({if (password != null) 'password': password}),
    );
    return res.statusCode >= 200 && res.statusCode < 300;
  }

  Future<void> updateDescription(int id, String description) async {
    await auth.api.put(
      '/api/important-docs/$id',
      body: {'description': description},
    );
  }

  Future<void> delete(int id) async {
    await auth.api.delete('/api/important-docs/$id');
  }
}

class DocumentContent {
  DocumentContent({required this.bytes, required this.contentType});
  final Uint8List bytes;
  final String contentType;

  bool get isImage => contentType.startsWith('image/');
  bool get isPdf => contentType == 'application/pdf';
}

class WrongPasswordException implements Exception {
  @override
  String toString() => 'Wrong document password.';
}
