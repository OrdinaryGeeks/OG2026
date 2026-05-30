import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'package:provider/provider.dart';
import 'clothing_screen.dart';
import 'catalogues_screen.dart';
import 'tags_screen.dart';
import 'mirror_screen.dart';
import 'outfit_screen.dart';
import 'sign_in_screen.dart';
import '../providers/auth_provider.dart';
import '../providers/wardrobe_provider.dart';
import '../services/wardrobe_backup_driver.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  int _currentIndex = 0;

  final List<Widget> _screens = const [
    ClothingScreen(),
    CataloguesScreen(),
    TagsScreen(),
    MirrorScreen(),
    OutfitScreen(),
    SignInScreen(),
  ];

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: _screens[_currentIndex],
      // The Mirror tab has its own FAB-style controls; the Account tab is
      // just sign-in UI. Show the upload FAB on every other tab so the
      // user can push wardrobe data to the web without leaving the app.
      floatingActionButton: (_currentIndex == 3 || _currentIndex == 5)
          ? null
          : UploadButton(
              label: 'Sync',
              icon: Icons.cloud_sync,
              driversBuilder: () => [
                WardrobeBackupDriver(
                  sessionProvider: () =>
                      context.read<AuthProvider>().session,
                  onAfterDownload: () =>
                      context.read<WardrobeProvider>().loadAll(),
                ),
              ],
            ),
      bottomNavigationBar: BottomNavigationBar(
        currentIndex: _currentIndex,
        onTap: (i) => setState(() => _currentIndex = i),
        items: const [
          BottomNavigationBarItem(
              icon: Icon(Icons.checkroom), label: 'Clothing'),
          BottomNavigationBarItem(
              icon: Icon(Icons.collections_bookmark), label: 'Catalogues'),
          BottomNavigationBarItem(
              icon: Icon(Icons.label_outline), label: 'Tags'),
          BottomNavigationBarItem(
              icon: Icon(Icons.person_outline), label: 'Mirror'),
          BottomNavigationBarItem(
              icon: Icon(Icons.style), label: 'Outfit'),
          BottomNavigationBarItem(
              icon: Icon(Icons.account_circle_outlined), label: 'Account'),
        ],
      ),
    );
  }
}
