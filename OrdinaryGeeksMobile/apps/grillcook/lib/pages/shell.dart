import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../store/grillcook_store.dart';
import 'home_page.dart';
import 'cook_page.dart';
import 'knowledge_page.dart';
import 'history_page.dart';

class GrillCookShell extends StatefulWidget {
  const GrillCookShell({super.key});
  @override
  State<GrillCookShell> createState() => _GrillCookShellState();
}

class _GrillCookShellState extends State<GrillCookShell> {
  int _index = 0;

  @override
  void initState() {
    super.initState();
    // Kick off the initial loads. Pages also re-fetch on demand, so this
    // is just a courtesy to fill the cache before the user navigates.
    final store = context.read<GrillCookStore>();
    Future.microtask(() async {
      await Future.wait([
        store.refreshEntries(),
        store.refreshSessions(),
      ]);
    });
  }

  static const _titles = ['Home', 'Cook Now', 'Knowledge', 'History'];

  Widget _bodyFor(int i) {
    switch (i) {
      case 0: return const HomePage();
      case 1: return const CookPage();
      case 2: return const KnowledgePage();
      case 3: return const HistoryPage();
    }
    return const HomePage();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_titles[_index]),
        // No UploadButton here — unlike Budget mobile. Cooking data is
        // server-readable; all writes go straight to /api/grillcook/*.
      ),
      // IndexedStack preserves each tab's state (including a live cook timer)
      // when the user jumps between tabs.
      body: IndexedStack(index: _index, children: List.generate(4, _bodyFor)),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _index,
        onDestinationSelected: (i) => setState(() => _index = i),
        destinations: const [
          NavigationDestination(icon: Icon(Icons.home_outlined),         selectedIcon: Icon(Icons.home),         label: 'Home'),
          NavigationDestination(icon: Icon(Icons.outdoor_grill_outlined), selectedIcon: Icon(Icons.outdoor_grill), label: 'Cook'),
          NavigationDestination(icon: Icon(Icons.menu_book_outlined),    selectedIcon: Icon(Icons.menu_book),    label: 'Knowledge'),
          NavigationDestination(icon: Icon(Icons.history_outlined),      selectedIcon: Icon(Icons.history),      label: 'History'),
        ],
      ),
    );
  }
}
