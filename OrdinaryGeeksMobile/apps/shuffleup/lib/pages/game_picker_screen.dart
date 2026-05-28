import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/auth_provider.dart';
import 'lobby_screen.dart';
import 'spades_lobby_screen.dart';
import 'hearts_lobby_screen.dart';
import 'gin_rummy_lobby_screen.dart';
import 'poker_lobby_screen.dart';

/// Home after sign-in: choose a game.
class GamePickerScreen extends StatelessWidget {
  const GamePickerScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final auth = context.read<AuthProvider>();
    return Scaffold(
      appBar: AppBar(
        title: const Text('ShuffleUp'),
        actions: [IconButton(icon: const Icon(Icons.logout), onPressed: () => auth.logout())],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          _GameTile(
            icon: Icons.casino,
            title: 'Blackjack',
            subtitle: 'Beat the dealer. Solo vs computer or a shared table.',
            onTap: () => Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => const LobbyScreen())),
          ),
          const SizedBox(height: 12),
          _GameTile(
            icon: Icons.style,
            title: 'Spades',
            subtitle: 'Partnership trick-taking to 250. Bid, then take your tricks.',
            onTap: () => Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => const SpadesLobbyScreen())),
          ),
          const SizedBox(height: 12),
          _GameTile(
            icon: Icons.favorite,
            title: 'Hearts',
            subtitle: 'Dodge hearts and the Queen of Spades. Lowest score wins.',
            onTap: () => Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => const HeartsLobbyScreen())),
          ),
          const SizedBox(height: 12),
          _GameTile(
            icon: Icons.dashboard,
            title: 'Gin Rummy',
            subtitle: 'Two-player draw & discard. Build runs and sets, then knock or go gin.',
            onTap: () => Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => const GinRummyLobbyScreen())),
          ),
          const SizedBox(height: 12),
          _GameTile(
            icon: Icons.spa,
            title: 'Poker',
            subtitle: "Texas Hold'em or Five-Card Draw vs players or bots. Bet, bluff, take the pot.",
            onTap: () => Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => const PokerLobbyScreen())),
          ),
        ],
      ),
    );
  }
}

class _GameTile extends StatelessWidget {
  const _GameTile({required this.icon, required this.title, required this.subtitle, required this.onTap});

  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: ListTile(
        leading: Icon(icon, size: 36),
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 18)),
        subtitle: Text(subtitle),
        trailing: const Icon(Icons.chevron_right),
        onTap: onTap,
      ),
    );
  }
}
