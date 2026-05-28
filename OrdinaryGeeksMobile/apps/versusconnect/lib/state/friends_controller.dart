import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../api/vc_api.dart';
import '../models/friend.dart';

class FriendsController extends ChangeNotifier {
  FriendsController(AuthClient client) : _api = VcApi(client.api);

  final VcApi _api;
  List<Friend> _friends = [];
  bool _busy = false;
  String? _error;

  List<Friend> get friends => _friends;
  bool get busy => _busy;
  String? get error => _error;

  Future<void> load() async {
    _setBusy(true);
    try {
      _friends = await _api.friends();
      _error = null;
    } catch (e) {
      _error = e.toString();
    } finally {
      _setBusy(false);
    }
  }

  Future<void> request(String userId) async {
    await _api.requestFriend(userId);
    await load();
  }

  Future<void> accept(int id) async {
    await _api.acceptFriend(id);
    await load();
  }

  Future<void> decline(int id) async {
    await _api.declineFriend(id);
    await load();
  }

  Future<void> remove(int id) async {
    await _api.removeFriend(id);
    await load();
  }

  void _setBusy(bool v) {
    _busy = v;
    notifyListeners();
  }
}
