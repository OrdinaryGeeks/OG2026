import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../providers/nutrition_provider.dart';
import '../../models/nutrition_models.dart';
import 'auth_screen.dart';
import 'nutrition_form_screen.dart';
import 'nutrition_detail_widget.dart';
import 'user_lists_screen.dart';
import 'admin_review_screen.dart';

class NutritionHubScreen extends StatefulWidget {
  const NutritionHubScreen({super.key});

  @override
  State<NutritionHubScreen> createState() => _NutritionHubScreenState();
}

class _NutritionHubScreenState extends State<NutritionHubScreen>
    with SingleTickerProviderStateMixin {
  late TabController _tabCtrl;
  final TextEditingController _searchCtrl = TextEditingController();

  @override
  void initState() {
    super.initState();
    _tabCtrl = TabController(length: 4, vsync: this);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final np = context.read<NutritionProvider>();
      if (np.isLoggedIn) {
        np.syncMyItems();
        np.loadApproved();
        np.loadCommunity();
        np.searchUserLists();
      }
    });
  }

  @override
  void dispose() {
    _tabCtrl.dispose();
    _searchCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Consumer<NutritionProvider>(
      builder: (ctx, np, _) {
        if (!np.isLoggedIn) {
          return const AuthScreen();
        }

        return Scaffold(
          appBar: AppBar(
            title: const Text('Nutrition'),
            actions: [
              if (np.isAdmin)
                IconButton(
                  icon: const Icon(Icons.admin_panel_settings),
                  onPressed: () => Navigator.push(context,
                      MaterialPageRoute(builder: (_) => const AdminReviewScreen())),
                  tooltip: 'Admin Review',
                ),
              IconButton(
                icon: const Icon(Icons.logout),
                onPressed: () => np.logout(),
                tooltip: 'Logout',
              ),
            ],
            bottom: TabBar(
              controller: _tabCtrl,
              indicatorColor: const Color(0xFFD4A373),
              labelColor: Colors.white,
              unselectedLabelColor: Colors.grey.shade400,
              isScrollable: true,
              tabs: const [
                Tab(text: 'My Items'),
                Tab(text: 'Approved'),
                Tab(text: 'Community'),
                Tab(text: 'User Lists'),
              ],
            ),
          ),
          body: TabBarView(
            controller: _tabCtrl,
            children: [
              _buildMyItems(np),
              _buildApproved(np),
              _buildCommunity(np),
              const UserListsScreen(),
            ],
          ),
          floatingActionButton: FloatingActionButton(
            onPressed: () => Navigator.push(context,
                MaterialPageRoute(builder: (_) => const NutritionFormScreen())),
            child: const Icon(Icons.add),
          ),
        );
      },
    );
  }

  // ─── My Items Tab ───
  Widget _buildMyItems(NutritionProvider np) {
    if (np.myItems.isEmpty) {
      return Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(Icons.restaurant_menu, size: 64, color: Colors.grey.shade400),
            const SizedBox(height: 12),
            Text('No nutrition items yet',
                style: TextStyle(color: Colors.grey.shade600)),
            const SizedBox(height: 4),
            Text('Tap + to add food items',
                style: TextStyle(fontSize: 12, color: Colors.grey.shade500)),
          ],
        ),
      );
    }
    return RefreshIndicator(
      onRefresh: () => np.syncMyItems(),
      child: ListView.builder(
        padding: const EdgeInsets.all(12),
        itemCount: np.myItems.length,
        itemBuilder: (ctx, i) => _NutritionCard(
          item: np.myItems[i],
          showOwner: false,
          onDelete: () => np.deleteItem(np.myItems[i]),
        ),
      ),
    );
  }

  // ─── Approved Tab ───
  Widget _buildApproved(NutritionProvider np) {
    return Column(
      children: [
        _searchBar(onSubmit: (q) => np.loadApproved(search: q)),
        Expanded(
          child: np.loading
              ? const Center(child: CircularProgressIndicator())
              : np.approvedItems.isEmpty
                  ? Center(child: Text('No approved items found',
                      style: TextStyle(color: Colors.grey.shade600)))
                  : RefreshIndicator(
                      onRefresh: () => np.loadApproved(),
                      child: ListView.builder(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        itemCount: np.approvedItems.length,
                        itemBuilder: (ctx, i) => _NutritionCard(
                          item: np.approvedItems[i],
                          showOwner: true,
                          showVoting: true,
                          showDownload: true,
                        ),
                      ),
                    ),
        ),
      ],
    );
  }

  // ─── Community Tab ───
  Widget _buildCommunity(NutritionProvider np) {
    return Column(
      children: [
        _searchBar(onSubmit: (q) => np.loadCommunity(search: q)),
        Expanded(
          child: np.loading
              ? const Center(child: CircularProgressIndicator())
              : np.communityItems.isEmpty
                  ? Center(child: Text('No community items found',
                      style: TextStyle(color: Colors.grey.shade600)))
                  : RefreshIndicator(
                      onRefresh: () => np.loadCommunity(),
                      child: ListView.builder(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        itemCount: np.communityItems.length,
                        itemBuilder: (ctx, i) => _NutritionCard(
                          item: np.communityItems[i],
                          showOwner: true,
                          showVoting: true,
                          showDownload: true,
                        ),
                      ),
                    ),
        ),
      ],
    );
  }

  Widget _searchBar({required ValueChanged<String> onSubmit}) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(12, 8, 12, 4),
      child: TextField(
        controller: _searchCtrl,
        decoration: InputDecoration(
          hintText: 'Search...',
          prefixIcon: const Icon(Icons.search, size: 20),
          border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
          contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
          isDense: true,
          suffixIcon: IconButton(
            icon: const Icon(Icons.clear, size: 18),
            onPressed: () {
              _searchCtrl.clear();
              onSubmit('');
            },
          ),
        ),
        onSubmitted: onSubmit,
      ),
    );
  }
}

// ─── Nutrition Card Widget ───
class _NutritionCard extends StatelessWidget {
  final NutritionItem item;
  final bool showOwner;
  final bool showVoting;
  final bool showDownload;
  final VoidCallback? onDelete;

  const _NutritionCard({
    required this.item,
    this.showOwner = false,
    this.showVoting = false,
    this.showDownload = false,
    this.onDelete,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.symmetric(vertical: 4),
      child: InkWell(
        onTap: () => showModalBottomSheet(
          context: context,
          isScrollControlled: true,
          shape: const RoundedRectangleBorder(
              borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
          builder: (_) => NutritionDetailSheet(item: item),
        ),
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(item.name,
                            style: const TextStyle(
                                fontWeight: FontWeight.w600, fontSize: 15)),
                        if (item.brand != null && item.brand!.isNotEmpty)
                          Text(item.brand!,
                              style: TextStyle(
                                  fontSize: 12, color: Colors.grey.shade600)),
                      ],
                    ),
                  ),
                  if (item.isAdminApproved)
                    Container(
                      padding: const EdgeInsets.symmetric(
                          horizontal: 6, vertical: 2),
                      decoration: BoxDecoration(
                        color: Colors.green.shade100,
                        borderRadius: BorderRadius.circular(8),
                      ),
                      child: Text('Approved',
                          style: TextStyle(
                              fontSize: 10, color: Colors.green.shade800)),
                    ),
                  if (onDelete != null)
                    IconButton(
                      icon: const Icon(Icons.delete_outline,
                          size: 20, color: Colors.red),
                      onPressed: onDelete,
                    ),
                ],
              ),
              const SizedBox(height: 6),
              // Quick macro summary
              Row(
                children: [
                  _macroChip('${item.calories.round()} cal'),
                  _macroChip('P ${item.proteinG.round()}g'),
                  _macroChip('C ${item.totalCarbsG.round()}g'),
                  _macroChip('F ${item.totalFatG.round()}g'),
                ],
              ),
              if (showOwner) ...[
                const SizedBox(height: 4),
                Text('by ${item.ownerUsername}',
                    style: TextStyle(fontSize: 11, color: Colors.grey.shade500)),
              ],
              if (showVoting || showDownload) ...[
                const SizedBox(height: 6),
                Row(
                  children: [
                    if (showVoting) ...[
                      _VoteButton(
                        icon: Icons.thumb_up_outlined,
                        count: item.upVotes,
                        active: item.myVote == 1,
                        onTap: () {
                          final np = context.read<NutritionProvider>();
                          np.vote(item.serverId!, item.myVote == 1 ? 0 : 1);
                        },
                      ),
                      const SizedBox(width: 8),
                      _VoteButton(
                        icon: Icons.thumb_down_outlined,
                        count: item.downVotes,
                        active: item.myVote == -1,
                        onTap: () {
                          final np = context.read<NutritionProvider>();
                          np.vote(item.serverId!, item.myVote == -1 ? 0 : -1);
                        },
                      ),
                      const SizedBox(width: 8),
                      Text('Score: ${item.netScore}',
                          style: TextStyle(
                              fontSize: 11, color: Colors.grey.shade600)),
                    ],
                    const Spacer(),
                    if (showDownload && item.serverId != null)
                      TextButton.icon(
                        icon: const Icon(Icons.download, size: 16),
                        label: const Text('Add to My List',
                            style: TextStyle(fontSize: 12)),
                        onPressed: () {
                          context
                              .read<NutritionProvider>()
                              .downloadItems([item.serverId!]);
                          ScaffoldMessenger.of(context).showSnackBar(
                            const SnackBar(
                                content: Text('Added to your list!')),
                          );
                        },
                      ),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }

  Widget _macroChip(String text) {
    return Container(
      margin: const EdgeInsets.only(right: 6),
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration: BoxDecoration(
        color: const Color(0xFFD4A373).withOpacity(0.15),
        borderRadius: BorderRadius.circular(8),
      ),
      child: Text(text, style: const TextStyle(fontSize: 11)),
    );
  }
}

class _VoteButton extends StatelessWidget {
  final IconData icon;
  final int count;
  final bool active;
  final VoidCallback onTap;

  const _VoteButton({
    required this.icon,
    required this.count,
    required this.active,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(8),
      child: Row(
        children: [
          Icon(icon,
              size: 18,
              color: active ? const Color(0xFFD4A373) : Colors.grey),
          const SizedBox(width: 2),
          Text('$count', style: TextStyle(fontSize: 11,
              color: active ? const Color(0xFFD4A373) : Colors.grey.shade600)),
        ],
      ),
    );
  }
}
