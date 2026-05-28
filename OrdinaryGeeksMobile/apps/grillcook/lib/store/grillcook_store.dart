import 'package:flutter/foundation.dart';
import '../api/grillcook_api.dart';
import '../models/models.dart';

/// Server-of-truth cache. Same pattern as the React Zustand store —
/// optimistic updates on delete/update, pessimistic on create.
class GrillCookStore extends ChangeNotifier {
  GrillCookStore({required this.api});

  final GrillCookApi api;

  // ── Knowledge ──
  List<KnowledgeEntry> _entries = [];
  bool _loadingEntries = false;
  String? _entriesError;

  List<KnowledgeEntry> get entries        => List.unmodifiable(_entries);
  bool                 get loadingEntries => _loadingEntries;
  String?              get entriesError   => _entriesError;

  // ── Sessions ──
  List<CookSession> _sessions = [];
  bool _loadingSessions = false;
  String? _sessionsError;

  List<CookSession> get sessions          => List.unmodifiable(_sessions);
  bool              get loadingSessions   => _loadingSessions;
  String?           get sessionsError     => _sessionsError;

  List<CookSession> get activeSessions =>
    _sessions.where((s) => s.isActive).toList();
  List<CookSession> get completedSessions =>
    _sessions.where((s) => !s.isActive).toList()
      ..sort((a, b) => b.startedAt.compareTo(a.startedAt));

  // ── Refresh ──

  Future<void> refreshEntries() async {
    _loadingEntries = true;
    _entriesError = null;
    notifyListeners();
    try {
      _entries = await api.listKnowledge();
    } catch (e) {
      _entriesError = _errMsg(e);
    } finally {
      _loadingEntries = false;
      notifyListeners();
    }
  }

  Future<void> refreshSessions() async {
    _loadingSessions = true;
    _sessionsError = null;
    notifyListeners();
    try {
      _sessions = await api.listSessions(limit: 100);
    } catch (e) {
      _sessionsError = _errMsg(e);
    } finally {
      _loadingSessions = false;
      notifyListeners();
    }
  }

  // ── Knowledge mutations ──

  Future<KnowledgeEntry> addEntry(KnowledgeWriteRequest req) async {
    final created = await api.createKnowledge(req);
    _entries = [..._entries, created];
    notifyListeners();
    return created;
  }

  Future<KnowledgeEntry> updateEntry(String id, KnowledgeWriteRequest req) async {
    final updated = await api.updateKnowledge(id, req);
    _entries = _entries.map((e) => e.id == id ? updated : e).toList();
    notifyListeners();
    return updated;
  }

  Future<void> removeEntry(String id) async {
    final prev = _entries;
    _entries = _entries.where((e) => e.id != id).toList();
    notifyListeners();
    try {
      await api.deleteKnowledge(id);
    } catch (e) {
      _entries = prev;
      _entriesError = _errMsg(e);
      notifyListeners();
      rethrow;
    }
  }

  KnowledgeEntry? findEntry(String id) {
    for (final e in _entries) {
      if (e.id == id) return e;
    }
    return null;
  }

  // ── Session mutations ──

  Future<CookSession> startSession(StartCookSessionRequest req) async {
    final created = await api.startSession(req);
    _sessions = [created, ..._sessions];
    notifyListeners();
    return created;
  }

  Future<CookSession> patchSession(String id, UpdateCookSessionRequest req) async {
    final updated = await api.patchSession(id, req);
    _sessions = _sessions.map((s) => s.id == id ? updated : s).toList();
    notifyListeners();
    return updated;
  }

  Future<CookSession> endSession(String id, EndCookSessionRequest req) async {
    final ended = await api.endSession(id, req);
    _sessions = _sessions.map((s) => s.id == id ? ended : s).toList();
    notifyListeners();
    return ended;
  }

  Future<void> removeSession(String id) async {
    final prev = _sessions;
    _sessions = _sessions.where((s) => s.id != id).toList();
    notifyListeners();
    try {
      await api.deleteSession(id);
    } catch (e) {
      _sessions = prev;
      _sessionsError = _errMsg(e);
      notifyListeners();
      rethrow;
    }
  }

  CookSession? findSession(String id) {
    for (final s in _sessions) {
      if (s.id == id) return s;
    }
    return null;
  }

  String _errMsg(Object e) {
    if (e is GrillCookApiException) return e.message;
    return e.toString();
  }
}
