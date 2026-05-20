import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../models/nutrition_models.dart';
import '../../providers/nutrition_provider.dart';
import 'nutrition_detail_widget.dart';

class UserListsScreen extends StatefulWidget {
  const UserListsScreen({super.key});

  @override
  State<UserListsScreen> createState() => _UserListsScreenState();
}

class _UserListsScreenState extends State<UserListsScreen> {
  final _searchCtrl = TextEditingController();
  String _sort = 'rating';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      context.read<NutritionProvider>().searchUserLists(sort: _sort);
    });
  }

  @override
  void dispose() {
    _searchCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Consumer<NutritionProvider>(
      builder: (ctx, np, _) {
        return Column(
          children: [
            // Search + sort
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 8, 12, 0),
              child: Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _searchCtrl,
                      decoration: InputDecoration(
                        hintText: 'Search users...',
                        prefixIcon: const Icon(Icons.search, size: 20),
                        border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(12)),
                        contentPadding: const EdgeInsets.symmetric(
                            horizontal: 14, vertical: 8),
                        isDense: true,
                      ),
                      onSubmitted: (q) =>
                          np.searchUserLists(search: q, sort: _sort),
                    ),
                  ),
                  const SizedBox(width: 8),
                  PopupMenuButton<String>(
                    icon: const Icon(Icons.sort),
                    onSelected: (v) {
                      setState(() => _sort = v);
                      np.searchUserLists(
                          search: _searchCtrl.text, sort: v);
                    },
                    itemBuilder: (_) => const [
                      PopupMenuItem(
                          value: 'rating', child: Text('Sort by Rating')),
                      PopupMenuItem(
                          value: 'items', child: Text('Sort by # Items')),
                      PopupMenuItem(
                          value: 'newest', child: Text('Sort by Newest')),
                    ],
                  ),
                ],
              ),
            ),

            const SizedBox(height: 4),

            Expanded(
              child: np.loading
                  ? const Center(child: CircularProgressIndicator())
                  : np.userSummaries.isEmpty
                      ? Center(
                          child: Text('No users found',
                              style:
                                  TextStyle(color: Colors.grey.shade600)))
                      : ListView.builder(
                          padding: const EdgeInsets.symmetric(horizontal: 12),
                          itemCount: np.userSummaries.length,
                          itemBuilder: (ctx, i) {
                            final u = np.userSummaries[i];
                            return _UserSummaryCard(summary: u);
                          },
                        ),
            ),
          ],
        );
      },
    );
  }
}

class _UserSummaryCard extends StatelessWidget {
  final UserListSummary summary;
  const _UserSummaryCard({required this.summary});

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.symmetric(vertical: 4),
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: const Color(0xFFD4A373),
          child: Text(
            summary.username.isNotEmpty
                ? summary.username[0].toUpperCase()
                : '?',
            style: const TextStyle(
                color: Colors.white, fontWeight: FontWeight.bold),
          ),
        ),
        title: Text(summary.username,
            style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Row(
          children: [
            _badge(Icons.restaurant_menu, '${summary.itemCount} items'),
            const SizedBox(width: 12),
            _badge(Icons.star, summary.averageRating.toStringAsFixed(1)),
            const SizedBox(width: 12),
            _badge(Icons.how_to_vote, '${summary.totalVotes} votes'),
          ],
        ),
        trailing: const Icon(Icons.chevron_right),
        onTap: () => _openUserItems(context),
      ),
    );
  }

  Widget _badge(IconData icon, String text) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 14, color: Colors.grey.shade500),
        const SizedBox(width: 2),
        Text(text,
            style: TextStyle(fontSize: 11, color: Colors.grey.shade600)),
      ],
    );
  }

  void _openUserItems(BuildContext context) async {
    final np = context.read<NutritionProvider>();
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (_) => const Center(child: CircularProgressIndicator()),
    );

    try {
      final items = await np.getUserItems(summary.userId);
      if (context.mounted) Navigator.pop(context); // close loading

      if (context.mounted) {
        Navigator.push(
          context,
          MaterialPageRoute(
            builder: (_) => _UserItemsPage(
              username: summary.username,
              items: items,
            ),
          ),
        );
      }
    } catch (e) {
      if (context.mounted) Navigator.pop(context);
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Error loading items: $e')),
        );
      }
    }
  }
}

class _UserItemsPage extends StatelessWidget {
  final String username;
  final List<NutritionItem> items;
  const _UserItemsPage({required this.username, required this.items});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text("$username's Items")),
      body: SafeArea(
        child: Column(
          children: [
            // Download all button
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 8, 12, 4),
              child: SizedBox(
                width: double.infinity,
                child: OutlinedButton.icon(
                  icon: const Icon(Icons.download),
                  label: Text('Download All ${items.length} Items to My List'),
                  onPressed: () {
                    final ids = items
                        .where((i) => i.serverId != null)
                        .map((i) => i.serverId!)
                        .toList();
                    if (ids.isEmpty) return;
                    context.read<NutritionProvider>().downloadItems(ids);
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(
                          content: Text('Downloading items to your list...')),
                    );
                  },
                ),
              ),
            ),
            Expanded(
              child: ListView.builder(
                padding: const EdgeInsets.symmetric(horizontal: 12),
                itemCount: items.length,
                itemBuilder: (ctx, i) {
                  final item = items[i];
                  return Card(
                    margin: const EdgeInsets.symmetric(vertical: 4),
                    child: ListTile(
                      title: Text(item.name,
                          style: const TextStyle(fontWeight: FontWeight.w600)),
                      subtitle: Text(
                        '${item.calories.round()} cal · P${item.proteinG.round()} · C${item.totalCarbsG.round()} · F${item.totalFatG.round()}  |  Score: ${item.netScore}',
                        style: const TextStyle(fontSize: 12),
                      ),
                      trailing: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            icon: const Icon(Icons.download, size: 20),
                            onPressed: () {
                              if (item.serverId == null) return;
                              context
                                  .read<NutritionProvider>()
                                  .downloadItems([item.serverId!]);
                              ScaffoldMessenger.of(context).showSnackBar(
                                SnackBar(
                                    content:
                                        Text('"${item.name}" added!')),
                              );
                            },
                          ),
                        ],
                      ),
                      onTap: () => showModalBottomSheet(
                        context: context,
                        isScrollControlled: true,
                        shape: const RoundedRectangleBorder(
                            borderRadius: BorderRadius.vertical(
                                top: Radius.circular(20))),
                        builder: (_) => NutritionDetailSheet(item: item),
                      ),
                    ),
                  );
                },
              ),
            ),
          ],
        ),
      ),
    );
  }
}
