import 'package:flutter/material.dart';

import 'friends_screen.dart';
import 'map_screen.dart';
import 'mine_screen.dart';
import 'nearby_screen.dart';
import 'profile_screen.dart';

/// Bottom-nav with the five top-level destinations. IndexedStack keeps
/// each tab's scroll/form state across tab switches — important for the
/// host form so a user can flip to Nearby to grab coords and come back.
class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  int _index = 0;

  static const _tabs = <Widget>[
    NearbyScreen(),
    MapScreen(),
    MineScreen(),
    FriendsScreen(),
    ProfileScreen(),
  ];

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: IndexedStack(index: _index, children: _tabs),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _index,
        onDestinationSelected: (i) => setState(() => _index = i),
        destinations: const [
          NavigationDestination(icon: Icon(Icons.event), label: 'Nearby'),
          NavigationDestination(icon: Icon(Icons.map), label: 'Map'),
          NavigationDestination(icon: Icon(Icons.calendar_today), label: 'Mine'),
          NavigationDestination(icon: Icon(Icons.group), label: 'Friends'),
          NavigationDestination(icon: Icon(Icons.person), label: 'Me'),
        ],
      ),
    );
  }
}
