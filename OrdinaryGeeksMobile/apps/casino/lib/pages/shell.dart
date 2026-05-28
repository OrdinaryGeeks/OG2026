import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';

import '../api/casino_api.dart';
import '../providers/auth_provider.dart';
import '../sync/casino_sync_driver.dart';
import '../sync/event_queue.dart';
import 'sessions_page.dart';
import 'stats_page.dart';
import 'table_mode_page.dart';

class CasinoShell extends StatefulWidget {
  const CasinoShell({super.key});

  @override
  State<CasinoShell> createState() => _CasinoShellState();
}

class _CasinoShellState extends State<CasinoShell> {
  int _index = 0;
  late final CasinoApi _api;

  static const _titles = ['Sessions', 'Table Mode', 'Stats'];

  @override
  void initState() {
    super.initState();
    final auth = context.read<AuthProvider>();
    _api = CasinoApi(
      baseUrl: auth.baseUrl,
      tokenProvider: () async => context.read<AuthProvider>().token,
    );
  }

  /// Built lazily on tap so the driver reads the freshest auth + queue state.
  List<SyncDriver> _buildDrivers() {
    return [
      CasinoSyncDriver(api: _api, queue: context.read<EventQueue>()),
    ];
  }

  @override
  Widget build(BuildContext context) {
    final pages = [
      SessionsPage(api: _api),
      TableModePage(api: _api, queue: context.read<EventQueue>()),
      StatsPage(api: _api),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Text(_titles[_index]),
        actions: [
          UploadButton(driversBuilder: _buildDrivers),
          PopupMenuButton<String>(
            onSelected: (v) {
              if (v == 'logout') context.read<AuthProvider>().logout();
            },
            itemBuilder: (_) => const [
              PopupMenuItem(value: 'logout', child: Text('Log out')),
            ],
          ),
        ],
      ),
      body: IndexedStack(index: _index, children: pages),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _index,
        onDestinationSelected: (i) => setState(() => _index = i),
        destinations: const [
          NavigationDestination(icon: Icon(Icons.list_alt), label: 'Sessions'),
          NavigationDestination(icon: Icon(Icons.casino), label: 'Table'),
          NavigationDestination(icon: Icon(Icons.bar_chart), label: 'Stats'),
        ],
      ),
    );
  }
}
