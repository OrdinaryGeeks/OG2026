import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../api/budget_api.dart';
import '../providers/auth_provider.dart';
import '../store/budget_store.dart';
import '../sync/budget_sync_driver.dart';
import 'dashboard_page.dart';
import 'income_page.dart';
import 'bills_page.dart';
import 'expenses_page.dart';
import 'accountability_page.dart';

class BudgetShell extends StatefulWidget {
  const BudgetShell({super.key});
  @override
  State<BudgetShell> createState() => _BudgetShellState();
}

class _BudgetShellState extends State<BudgetShell> {
  int _index = 0;
  bool _downloading = false;

  static const _pages = <Widget>[
    DashboardPage(),
    IncomePage(),
    BillsPage(),
    ExpensesPage(),
    AccountabilityPage(),
  ];

  static const _titles = ['Dashboard', 'Income', 'Bills', 'Expenses', 'Accountability'];

  /// Built lazily on tap so the driver reads the freshest auth + store state.
  BudgetSyncDriver _buildDriver() {
    final auth = context.read<AuthProvider>();
    return BudgetSyncDriver(
      store: context.read<BudgetStore>(),
      api: BudgetApi(
        baseUrl: auth.baseUrl,
        tokenProvider: () async => auth.token,
      ),
      promptPassword: () => showPasswordDialog(context),
    );
  }

  List<SyncDriver> _buildDrivers() => [_buildDriver()];

  /// Replace local data with the cloud snapshot. Confirms first (it overwrites
  /// whatever is on the device), then the driver prompts for the password.
  Future<void> _downloadFromCloud() async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Download from cloud'),
        content: const Text(
          'This replaces the budget data on this device with the copy saved in '
          'the cloud. Any changes here that you have not uploaded will be lost.',
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Download')),
        ],
      ),
    );
    if (confirm != true || !mounted) return;

    // Capture context-derived values up front so we don't touch `context`
    // after the download's async gaps.
    final messenger = ScaffoldMessenger.of(context);
    final errorColor = Theme.of(context).colorScheme.error;
    final driver = _buildDriver();
    setState(() => _downloading = true);
    try {
      final result = await driver.download((_) {});
      messenger.showSnackBar(SnackBar(content: Text(result.message)));
    } catch (e) {
      final msg = e is StateError ? e.message : e.toString();
      messenger.showSnackBar(SnackBar(content: Text(msg), backgroundColor: errorColor));
    } finally {
      if (mounted) setState(() => _downloading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_titles[_index]),
        actions: [
          // Pull the cloud copy down onto this device.
          _downloading
              ? const Padding(
                  padding: EdgeInsets.all(14),
                  child: SizedBox(width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2)),
                )
              : IconButton(
                  tooltip: 'Download from cloud',
                  icon: const Icon(Icons.cloud_download_outlined),
                  onPressed: _downloadFromCloud,
                ),
          // Shared upload button — knows nothing about Budget specifically;
          // it builds and runs the drivers returned by [driversBuilder].
          UploadButton(driversBuilder: _buildDrivers),
          PopupMenuButton<String>(
            onSelected: (v) {
              if (v == 'signOut') context.read<AuthProvider>().logout();
            },
            itemBuilder: (_) => const [
              PopupMenuItem(value: 'signOut', child: Text('Sign out')),
            ],
          ),
        ],
      ),
      body: IndexedStack(index: _index, children: _pages),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _index,
        onDestinationSelected: (i) => setState(() => _index = i),
        destinations: const [
          NavigationDestination(icon: Icon(Icons.dashboard_outlined),     selectedIcon: Icon(Icons.dashboard),       label: 'Home'),
          NavigationDestination(icon: Icon(Icons.payments_outlined),      selectedIcon: Icon(Icons.payments),         label: 'Income'),
          NavigationDestination(icon: Icon(Icons.receipt_long_outlined),  selectedIcon: Icon(Icons.receipt_long),     label: 'Bills'),
          NavigationDestination(icon: Icon(Icons.shopping_bag_outlined),  selectedIcon: Icon(Icons.shopping_bag),     label: 'Expenses'),
          NavigationDestination(icon: Icon(Icons.fact_check_outlined),    selectedIcon: Icon(Icons.fact_check),       label: 'Track'),
        ],
      ),
    );
  }
}
