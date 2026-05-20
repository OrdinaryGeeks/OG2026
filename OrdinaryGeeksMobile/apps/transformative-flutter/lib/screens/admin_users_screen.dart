import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import 'package:intl/intl.dart';

import '../services/api_service.dart';

/// Admin-only: list all users in the system and tap into any one to see
/// (and promote) their personal food entries.
class AdminUsersScreen extends StatefulWidget {
  const AdminUsersScreen({super.key});

  @override
  State<AdminUsersScreen> createState() => _AdminUsersScreenState();

  static String _normalize(String url) =>
      url.endsWith('/') ? url.substring(0, url.length - 1) : url;
}

class _AdminUsersScreenState extends State<AdminUsersScreen> {
  List<_UserSummary>? _users;
  String? _error;
  String _filter = '';

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _users = null;
      _error = null;
    });
    final api = ApiService.instance;
    try {
      final resp = await http.get(
        Uri.parse('${AdminUsersScreen._normalize(api.baseUrl)}/api/admin/users'),
        headers: {
          'Authorization': 'Bearer ${api.auth!.token}',
          'Accept': 'application/json',
        },
      ).timeout(const Duration(seconds: 30));
      if (resp.statusCode != 200) {
        setState(() => _error = 'HTTP ${resp.statusCode}: ${resp.body}');
        return;
      }
      final list = jsonDecode(resp.body) as List<dynamic>;
      setState(() {
        _users = list
            .map((j) => _UserSummary.fromJson(j as Map<String, dynamic>))
            .toList();
      });
    } catch (e) {
      setState(() => _error = e.toString());
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Users'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: _load,
          ),
        ],
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(56),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(12, 0, 12, 8),
            child: TextField(
              decoration: InputDecoration(
                hintText: 'Filter by email…',
                prefixIcon: const Icon(Icons.search, size: 20),
                isDense: true,
                fillColor: Theme.of(context).colorScheme.surface,
                filled: true,
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(8),
                    borderSide: BorderSide.none),
              ),
              onChanged: (v) =>
                  setState(() => _filter = v.toLowerCase().trim()),
            ),
          ),
        ),
      ),
      body: _error != null
          ? Center(child: Text(_error!))
          : _users == null
              ? const Center(child: CircularProgressIndicator())
              : _users!.isEmpty
                  ? const Center(child: Text('No users.'))
                  : _buildList(),
    );
  }

  Widget _buildList() {
    final filtered = _filter.isEmpty
        ? _users!
        : _users!.where((u) => u.email.toLowerCase().contains(_filter)).toList();
    return ListView.separated(
      padding: const EdgeInsets.all(8),
      itemCount: filtered.length,
      separatorBuilder: (_, __) => const Divider(height: 1),
      itemBuilder: (_, i) {
        final u = filtered[i];
        return ListTile(
          leading: CircleAvatar(
            child: Text(u.email.isNotEmpty
                ? u.email[0].toUpperCase()
                : '?'),
          ),
          title: Row(
            children: [
              Expanded(
                  child: Text(u.displayName?.isNotEmpty == true
                      ? u.displayName!
                      : u.email)),
              if (u.isAdmin)
                Container(
                  padding: const EdgeInsets.symmetric(
                      horizontal: 6, vertical: 2),
                  decoration: BoxDecoration(
                    color: Colors.amber.shade100,
                    borderRadius: BorderRadius.circular(4),
                  ),
                  child: Text('ADMIN',
                      style: TextStyle(
                          fontSize: 9,
                          fontWeight: FontWeight.bold,
                          color: Colors.amber.shade800)),
                ),
            ],
          ),
          subtitle: Text(
              '${u.email}  •  ${u.foodItemCount} foods  •  ${DateFormat('MMM d, y').format(u.createdAt.toLocal())}'),
          trailing: const Icon(Icons.chevron_right),
          onTap: () => Navigator.push(
            context,
            MaterialPageRoute(
              builder: (_) => _UserFoodsScreen(user: u),
            ),
          ),
        );
      },
    );
  }
}

// ── A user's food list (admin view) ───────────────────────────────────────────

class _UserFoodsScreen extends StatefulWidget {
  const _UserFoodsScreen({required this.user});
  final _UserSummary user;

  @override
  State<_UserFoodsScreen> createState() => _UserFoodsScreenState();
}

class _UserFoodsScreenState extends State<_UserFoodsScreen> {
  List<_AdminFoodItem>? _items;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _items = null;
      _error = null;
    });
    final api = ApiService.instance;
    try {
      final resp = await http.get(
        Uri.parse(
            '${AdminUsersScreen._normalize(api.baseUrl)}/api/admin/users/${widget.user.id}/foods?pageSize=500'),
        headers: {
          'Authorization': 'Bearer ${api.auth!.token}',
          'Accept': 'application/json',
        },
      ).timeout(const Duration(seconds: 30));
      if (resp.statusCode != 200) {
        setState(() => _error = 'HTTP ${resp.statusCode}: ${resp.body}');
        return;
      }
      final body = jsonDecode(resp.body) as Map<String, dynamic>;
      final list = body['items'] as List<dynamic>;
      setState(() {
        _items = list
            .map((j) => _AdminFoodItem.fromJson(j as Map<String, dynamic>))
            .toList();
      });
    } catch (e) {
      setState(() => _error = e.toString());
    }
  }

  Future<void> _promote(_AdminFoodItem item) async {
    final api = ApiService.instance;
    try {
      final resp = await http.post(
        Uri.parse(
            '${AdminUsersScreen._normalize(api.baseUrl)}/api/admin/promote/${item.id}'),
        headers: {
          'Authorization': 'Bearer ${api.auth!.token}',
          'Accept': 'application/json',
        },
      ).timeout(const Duration(seconds: 30));
      if (resp.statusCode >= 200 && resp.statusCode < 300) {
        if (!mounted) return;
        setState(() => item.promotedToGlobal = true);
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text('Promoted "${item.name}" to global library.')));
      } else {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text('Promote failed: HTTP ${resp.statusCode}')));
      }
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text('Promote error: $e')));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Foods', style: TextStyle(fontSize: 16)),
            Text(widget.user.email,
                style: const TextStyle(fontSize: 11, color: Colors.white70)),
          ],
        ),
        actions: [
          IconButton(icon: const Icon(Icons.refresh), onPressed: _load),
        ],
      ),
      body: _error != null
          ? Center(child: Text(_error!))
          : _items == null
              ? const Center(child: CircularProgressIndicator())
              : _items!.isEmpty
                  ? const Center(child: Text('No foods saved yet.'))
                  : ListView.separated(
                      padding: const EdgeInsets.all(8),
                      itemCount: _items!.length,
                      separatorBuilder: (_, __) =>
                          const Divider(height: 1),
                      itemBuilder: (_, i) {
                        final item = _items![i];
                        return ListTile(
                          title: Row(
                            children: [
                              Expanded(child: Text(item.name)),
                              if (item.promotedToGlobal)
                                Container(
                                  padding: const EdgeInsets.symmetric(
                                      horizontal: 6, vertical: 2),
                                  decoration: BoxDecoration(
                                    color: Colors.green.shade100,
                                    borderRadius: BorderRadius.circular(4),
                                  ),
                                  child: const Text('GLOBAL',
                                      style: TextStyle(
                                          fontSize: 9,
                                          fontWeight: FontWeight.bold)),
                                ),
                            ],
                          ),
                          subtitle: Text(
                              '${item.brand.isEmpty ? "—" : item.brand}  '
                              '•  ${item.servingSize} ${item.servingUnit}  '
                              '${item.calories != null ? "•  ${item.calories!.round()} cal" : ""}'),
                          trailing: item.promotedToGlobal
                              ? null
                              : IconButton(
                                  icon: const Icon(Icons.publish),
                                  tooltip: 'Promote to global library',
                                  onPressed: () => _promote(item),
                                ),
                        );
                      },
                    ),
    );
  }
}

// ── DTOs (kept local since they're admin-only) ───────────────────────────────

class _UserSummary {
  final String id;
  final String email;
  final String? displayName;
  final DateTime createdAt;
  final int foodItemCount;
  final bool isAdmin;
  _UserSummary({
    required this.id,
    required this.email,
    required this.displayName,
    required this.createdAt,
    required this.foodItemCount,
    required this.isAdmin,
  });
  factory _UserSummary.fromJson(Map<String, dynamic> j) => _UserSummary(
        id: j['id'] as String,
        email: j['email'] as String? ?? '',
        displayName: j['displayName'] as String?,
        createdAt:
            DateTime.tryParse(j['createdAt'] as String? ?? '') ??
                DateTime.now(),
        foodItemCount: (j['foodItemCount'] as num?)?.toInt() ?? 0,
        isAdmin: (j['isAdmin'] as bool?) ?? false,
      );
}

class _AdminFoodItem {
  final String id;
  final String name;
  final String brand;
  final double servingSize;
  final String servingUnit;
  final double? calories;
  bool promotedToGlobal;
  _AdminFoodItem({
    required this.id,
    required this.name,
    required this.brand,
    required this.servingSize,
    required this.servingUnit,
    required this.calories,
    required this.promotedToGlobal,
  });
  factory _AdminFoodItem.fromJson(Map<String, dynamic> j) => _AdminFoodItem(
        id: j['id'] as String,
        name: j['name'] as String? ?? '',
        brand: j['brand'] as String? ?? '',
        servingSize: (j['servingSize'] as num?)?.toDouble() ?? 1,
        servingUnit: j['servingUnit'] as String? ?? 'serving',
        calories: (((j['nutrition'] as Map<String, dynamic>?) ?? {})['calories']
            as num?)?.toDouble(),
        promotedToGlobal: (j['promotedToGlobal'] as bool?) ?? false,
      );
}
