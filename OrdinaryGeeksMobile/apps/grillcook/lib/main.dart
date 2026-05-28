import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'api/grillcook_api.dart';
import 'pages/shell.dart';
import 'services/auth_store.dart';
import 'services/cook_alarm_service.dart';
import 'store/grillcook_store.dart';
import 'widgets/auth_gate.dart';

/// Backend base URL. Pass at build time:
///   flutter run --dart-define=OG_API_BASE=https://api.ordinarygeeks.com
/// Default = Android emulator's loopback to the host (port 5080).
const String kApiBase = String.fromEnvironment(
  'OG_API_BASE',
  defaultValue: 'http://10.0.2.2:5080',
);

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Auth + notifications boot in parallel.
  final results = await Future.wait<Object?>([
    AuthStore.init(apiBase: kApiBase, sections: const ['grillcook']),
    CookAlarmService.instance.init(),
  ]);
  final auth = results[0] as AuthStore;

  final api   = GrillCookApi(baseUrl: kApiBase, auth: auth);
  final store = GrillCookStore(api: api);

  runApp(GrillCookApp(store: store, auth: auth));
}

class GrillCookApp extends StatelessWidget {
  const GrillCookApp({super.key, required this.store, required this.auth});

  final GrillCookStore store;
  final AuthStore      auth;

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider<GrillCookStore>.value(value: store),
        ChangeNotifierProvider<AuthStore>.value(value: auth),
      ],
      child: MaterialApp(
        title: 'Grill-Cook Optimizer',
        debugShowCheckedModeBanner: false,
        theme: ThemeData(
          // Smoky charcoal + ember orange — same palette as the web section.
          colorScheme: ColorScheme.fromSeed(
            seedColor: const Color(0xff3e2723),
            secondary: const Color(0xffe65100),
            brightness: Brightness.light,
          ),
          useMaterial3: true,
        ),
        darkTheme: ThemeData(
          colorScheme: ColorScheme.fromSeed(
            seedColor: const Color(0xff3e2723),
            secondary: const Color(0xffe65100),
            brightness: Brightness.dark,
          ),
          useMaterial3: true,
        ),
        home: const AuthGate(child: GrillCookShell()),
      ),
    );
  }
}
