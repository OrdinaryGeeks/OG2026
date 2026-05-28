import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../models/models.dart';
import '../services/group_note_take_api.dart';
import 'assignments_screen.dart';
import 'groups_screen.dart';
import 'notes_screen.dart';
import 'questions_screen.dart';
import 'quiz_alerts_screen.dart';

/// Home shell — picks an active group (or steers the user to create/join
/// one) and houses bottom-nav tabs for the four collaboration features.
class HomeScreen extends StatefulWidget {
  const HomeScreen({
    super.key,
    required this.auth,
    required this.api,
    required this.onSignedOut,
  });

  final AuthClient auth;
  final GroupNoteTakeApi api;
  final VoidCallback onSignedOut;

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  int _tab = 0;
  List<StudyGroup> _groups = [];
  StudyGroup? _active;
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      final groups = await widget.api.listGroups();
      setState(() {
        _groups = groups;
        _active = groups.isEmpty ? null : groups.first;
        _loading = false;
      });
    } catch (e) {
      setState(() {
        _loading = false;
        _error = e.toString().replaceFirst('Exception: ', '');
      });
    }
  }

  Future<void> _signOut() async {
    await widget.auth.signOut();
    widget.onSignedOut();
  }

  Future<void> _openGroups() async {
    final changed = await Navigator.of(context).push<bool>(MaterialPageRoute(
      builder: (_) => GroupsScreen(api: widget.api),
    ));
    if (changed == true) await _load();
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (_error != null) {
      return Scaffold(
        appBar: AppBar(title: const Text('GroupNoteTake')),
        body: Center(child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(mainAxisSize: MainAxisSize.min, children: [
            Text('Could not load groups:\n$_error', textAlign: TextAlign.center),
            const SizedBox(height: 12),
            FilledButton(onPressed: _load, child: const Text('Retry')),
          ]),
        )),
      );
    }
    if (_active == null) {
      return Scaffold(
        appBar: AppBar(
          title: const Text('GroupNoteTake'),
          actions: [IconButton(onPressed: _signOut, icon: const Icon(Icons.logout))],
        ),
        body: Center(child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(mainAxisSize: MainAxisSize.min, children: [
            const Text("You aren't in any groups yet.", textAlign: TextAlign.center),
            const SizedBox(height: 12),
            FilledButton(onPressed: _openGroups, child: const Text('Create or join a group')),
          ]),
        )),
      );
    }

    final active = _active!;
    final screens = <Widget>[
      NotesScreen(api: widget.api, group: active),
      QuestionsScreen(api: widget.api, group: active),
      QuizAlertsScreen(api: widget.api, group: active),
      AssignmentsScreen(api: widget.api, group: active),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Text(active.name),
        actions: [
          IconButton(onPressed: _openGroups, icon: const Icon(Icons.group), tooltip: 'Groups'),
          PopupMenuButton<StudyGroup>(
            tooltip: 'Switch group',
            icon: const Icon(Icons.swap_horiz),
            onSelected: (g) => setState(() => _active = g),
            itemBuilder: (_) => _groups
                .map((g) => PopupMenuItem(value: g, child: Text(g.name)))
                .toList(),
          ),
          IconButton(onPressed: _signOut, icon: const Icon(Icons.logout), tooltip: 'Sign out'),
        ],
      ),
      body: IndexedStack(index: _tab, children: screens),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _tab,
        onDestinationSelected: (i) => setState(() => _tab = i),
        destinations: const [
          NavigationDestination(icon: Icon(Icons.notes), label: 'Notes'),
          NavigationDestination(icon: Icon(Icons.question_answer), label: 'Q&A'),
          NavigationDestination(icon: Icon(Icons.notifications), label: 'Quiz'),
          NavigationDestination(icon: Icon(Icons.assignment), label: 'Assignments'),
        ],
      ),
    );
  }
}
