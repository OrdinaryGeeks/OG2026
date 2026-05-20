import 'package:flutter/material.dart';
import 'clothing_screen.dart';
import 'catalogues_screen.dart';
import 'tags_screen.dart';
import 'mirror_screen.dart';
import 'outfit_screen.dart';
import 'nutrition/nutrition_hub_screen.dart';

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
    NutritionHubScreen(),
  ];

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: _screens[_currentIndex],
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
              icon: Icon(Icons.restaurant_menu), label: 'Nutrition'),
        ],
      ),
    );
  }
}
