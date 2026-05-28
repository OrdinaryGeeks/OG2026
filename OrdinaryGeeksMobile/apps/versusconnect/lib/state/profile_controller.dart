import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'package:path/path.dart' as p;

import '../api/vc_api.dart';
import '../models/profile.dart';

class ProfileController extends ChangeNotifier {
  ProfileController(this._authClient) : _api = VcApi(_authClient.api);

  final AuthClient _authClient;
  final VcApi _api;

  PlayerProfile? _profile;
  bool _busy = false;
  String? _error;

  PlayerProfile? get profile => _profile;
  bool get busy => _busy;
  String? get error => _error;

  Future<void> load() async {
    _setBusy(true);
    try {
      _profile = await _api.getMe();
      _error = null;
    } catch (e) {
      _error = e.toString();
    } finally {
      _setBusy(false);
    }
  }

  Future<void> save({
    required String displayName,
    String? bio,
    double? homeLatitude,
    double? homeLongitude,
  }) async {
    _setBusy(true);
    try {
      _profile = await _api.updateMe(
        displayName: displayName,
        bio: bio,
        homeLatitude: homeLatitude,
        homeLongitude: homeLongitude,
      );
      _error = null;
    } catch (e) {
      _error = e.toString();
      rethrow;
    } finally {
      _setBusy(false);
    }
  }

  Future<void> uploadAvatar(File file) async {
    _setBusy(true);
    try {
      final ext = p.extension(file.path).replaceFirst('.', '').toLowerCase();
      // image_picker hands us files with extensions like jpg/png; map them
      // back to the canonical MIME type the API check enforces (image/*).
      final contentType = switch (ext) {
        'jpg' || 'jpeg' => 'image/jpeg',
        'png' => 'image/png',
        'webp' => 'image/webp',
        'heic' => 'image/heic',
        _ => 'image/jpeg',
      };

      final presign = await _api.requestAvatarUpload(
        contentType: contentType,
        extension: ext.isEmpty ? null : ext,
      );
      await _api.uploadAvatarBytes(
        uploadUrl: presign.uploadUrl,
        file: file,
        contentType: contentType,
      );
      _profile = await _api.setAvatarObjectKey(presign.objectKey);
      _error = null;
    } catch (e) {
      _error = e.toString();
      rethrow;
    } finally {
      _setBusy(false);
    }
  }

  // The AuthClient is reachable through profile-dependent widgets that
  // want the *current* token (e.g. for SignalR or for raw HTTP not yet
  // wrapped by VcApi). Stays as a getter so we don't accidentally cache
  // a stale token in a field.
  AuthClient get authClient => _authClient;

  void _setBusy(bool v) {
    _busy = v;
    notifyListeners();
  }
}
