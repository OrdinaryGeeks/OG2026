import 'package:flutter/foundation.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../api/vc_api.dart';
import '../models/event.dart';
import '../models/geocode.dart';

class EventsController extends ChangeNotifier {
  EventsController(AuthClient client) : _api = VcApi(client.api);

  final VcApi _api;

  List<EventSummary> _nearby = [];
  List<EventSummary> _mine = [];
  bool _busy = false;
  String? _error;

  List<EventSummary> get nearby => _nearby;
  List<EventSummary> get mine => _mine;
  bool get busy => _busy;
  String? get error => _error;

  Future<void> loadNearby({
    required double latitude,
    required double longitude,
    double radiusKm = 25,
    int days = 14,
    int? gameType,
  }) async {
    _setBusy(true);
    try {
      _nearby = await _api.nearby(
        latitude: latitude,
        longitude: longitude,
        radiusKm: radiusKm,
        days: days,
        gameType: gameType,
      );
      _error = null;
    } catch (e) {
      _error = e.toString();
    } finally {
      _setBusy(false);
    }
  }

  Future<void> loadMine() async {
    _setBusy(true);
    try {
      _mine = await _api.mine();
      _error = null;
    } catch (e) {
      _error = e.toString();
    } finally {
      _setBusy(false);
    }
  }

  Future<EventDetail> getDetail(int eventId) => _api.getEvent(eventId);

  Future<EventDetail> create({
    required String title,
    String? description,
    required int gameType,
    String? gameLabel,
    required int mode,
    String? venueName,
    String? address,
    required double latitude,
    required double longitude,
    required DateTime startsAt,
    DateTime? endsAt,
    int? maxPlayers,
  }) async {
    final d = await _api.createEvent(
      title: title,
      description: description,
      gameType: gameType,
      gameLabel: gameLabel,
      mode: mode,
      venueName: venueName,
      address: address,
      latitude: latitude,
      longitude: longitude,
      startsAt: startsAt,
      endsAt: endsAt,
      maxPlayers: maxPlayers,
    );
    return d;
  }

  Future<void> join(int eventId, int status, {String? note}) async {
    await _api.join(eventId, status, note: note);
  }

  Future<void> withdraw(int eventId) async {
    await _api.withdraw(eventId);
  }

  Future<void> rateEvent(int eventId, int stars, {String? comment}) =>
      _api.rateEvent(eventId, stars, comment: comment);

  Future<void> ratePlayer(int eventId, String ratedUserId, int reliability, int fun, {String? comment}) =>
      _api.ratePlayer(eventId, ratedUserId, reliability, fun, comment: comment);

  Future<void> cancel(int eventId) => _api.cancelEvent(eventId);

  Future<List<GeocodeMatch>> geocode(String query) => _api.geocode(query);

  void _setBusy(bool v) {
    _busy = v;
    notifyListeners();
  }
}
