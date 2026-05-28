import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import 'config.dart';
import 'screens/home_screen.dart';
import 'screens/login_screen.dart';
import 'services/group_note_take_api.dart';

void main() {
  runApp(const GroupNoteTakeApp());
}

class GroupNoteTakeApp extends StatefulWidget {
  const GroupNoteTakeApp({super.key});

  @override
  State<GroupNoteTakeApp> createState() => _GroupNoteTakeAppState();
}

class _GroupNoteTakeAppState extends State<GroupNoteTakeApp> {
  late final AuthClient _auth = AuthClient(baseUrl: AppConfig.apiBaseUrl);
  late final GroupNoteTakeApi _api = GroupNoteTakeApi(_auth);
  bool _loading = true;
  bool _signedIn = false;

  @override
  void initState() {
    super.initState();
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    final session = await _auth.restore();
    if (mounted) {
      setState(() {
        _signedIn = session != null;
        _loading = false;
      });
    }
  }

  void _onSignedIn() => setState(() => _signedIn = true);
  void _onSignedOut() => setState(() => _signedIn = false);

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'GroupNoteTake',
      theme: ThemeData(
        useMaterial3: true,
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xff3949ab)),
      ),
      home: _buildHome(),
    );
  }

  Widget _buildHome() {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }
    if (!_signedIn) {
      return LoginScreen(auth: _auth, onSignedIn: _onSignedIn);
    }
    return HomeScreen(auth: _auth, api: _api, onSignedOut: _onSignedOut);
  }
}
