import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/auth_provider.dart';

/// Account tab — sign in / register / sign out. Replaces the auth UI that
/// used to live under `screens/nutrition/auth_screen.dart`. Existed so the
/// wardrobe upload button has a token source; the rest of the nutrition
/// surface has been removed.
class SignInScreen extends StatefulWidget {
  const SignInScreen({super.key});

  @override
  State<SignInScreen> createState() => _SignInScreenState();
}

class _SignInScreenState extends State<SignInScreen> {
  final _emailCtrl = TextEditingController();
  final _passwordCtrl = TextEditingController();
  final _displayNameCtrl = TextEditingController();
  bool _registerMode = false;

  @override
  void dispose() {
    _emailCtrl.dispose();
    _passwordCtrl.dispose();
    _displayNameCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Consumer<AuthProvider>(
      builder: (context, auth, _) => Scaffold(
        appBar: AppBar(title: const Text('Account')),
        body: SafeArea(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(20),
            child: auth.isLoggedIn
                ? _signedIn(context, auth)
                : _signedOut(context, auth),
          ),
        ),
      ),
    );
  }

  Widget _signedIn(BuildContext context, AuthProvider auth) {
    final s = auth.session!;
    final cs = Theme.of(context).colorScheme;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SizedBox(height: 16),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              children: [
                CircleAvatar(
                  radius: 32,
                  backgroundColor: cs.primary,
                  foregroundColor: cs.onPrimary,
                  child: Text(
                    (s.user.displayName.isNotEmpty
                            ? s.user.displayName[0]
                            : s.user.email[0])
                        .toUpperCase(),
                    style: const TextStyle(
                        fontSize: 22, fontWeight: FontWeight.bold),
                  ),
                ),
                const SizedBox(height: 12),
                Text(
                  s.user.displayName.isNotEmpty
                      ? s.user.displayName
                      : s.user.email,
                  style: const TextStyle(
                      fontWeight: FontWeight.bold, fontSize: 16),
                ),
                Text(s.user.email,
                    style:
                        TextStyle(color: cs.onSurfaceVariant, fontSize: 13)),
              ],
            ),
          ),
        ),
        const SizedBox(height: 12),
        Text(
          'Sign-in is shared across OrdinaryGeeks apps — signing out here '
          'also signs you out in TLife, PriceProof, and the other sibling '
          'apps that pick up the shared session.',
          style: TextStyle(
              fontSize: 12, color: Theme.of(context).colorScheme.onSurfaceVariant),
        ),
        const SizedBox(height: 16),
        OutlinedButton.icon(
          onPressed: auth.busy ? null : () => auth.logout(),
          icon: const Icon(Icons.logout),
          label: const Text('Sign out'),
        ),
      ],
    );
  }

  Widget _signedOut(BuildContext context, AuthProvider auth) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SizedBox(height: 8),
        Text(
          _registerMode ? 'Create account' : 'Sign in',
          style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 18),
        ),
        const SizedBox(height: 4),
        Text(
          'Signing in unlocks Upload to Web for your wardrobe.',
          style: TextStyle(
              fontSize: 12,
              color: Theme.of(context).colorScheme.onSurfaceVariant),
        ),
        const SizedBox(height: 16),
        if (_registerMode)
          Padding(
            padding: const EdgeInsets.only(bottom: 12),
            child: TextField(
              controller: _displayNameCtrl,
              textInputAction: TextInputAction.next,
              decoration: const InputDecoration(
                labelText: 'Display name',
                border: OutlineInputBorder(),
              ),
            ),
          ),
        TextField(
          controller: _emailCtrl,
          keyboardType: TextInputType.emailAddress,
          autocorrect: false,
          textInputAction: TextInputAction.next,
          decoration: const InputDecoration(
            labelText: 'Email',
            border: OutlineInputBorder(),
          ),
        ),
        const SizedBox(height: 12),
        TextField(
          controller: _passwordCtrl,
          obscureText: true,
          textInputAction: TextInputAction.done,
          decoration: const InputDecoration(
            labelText: 'Password',
            border: OutlineInputBorder(),
          ),
          onSubmitted: (_) => _submit(auth),
        ),
        if (auth.error != null) ...[
          const SizedBox(height: 12),
          Text(auth.error!,
              style: const TextStyle(color: Colors.red, fontSize: 13)),
        ],
        const SizedBox(height: 16),
        FilledButton(
          onPressed: auth.busy ? null : () => _submit(auth),
          child: auth.busy
              ? const SizedBox(
                  height: 18,
                  width: 18,
                  child: CircularProgressIndicator(
                      strokeWidth: 2, color: Colors.white),
                )
              : Text(_registerMode ? 'Create account' : 'Sign in'),
        ),
        const SizedBox(height: 8),
        TextButton(
          onPressed: auth.busy
              ? null
              : () => setState(() => _registerMode = !_registerMode),
          child: Text(_registerMode
              ? 'Have an account? Sign in'
              : 'No account? Register'),
        ),
      ],
    );
  }

  Future<void> _submit(AuthProvider auth) async {
    final email = _emailCtrl.text.trim();
    final password = _passwordCtrl.text;
    if (email.isEmpty || password.isEmpty) return;
    if (_registerMode) {
      final name = _displayNameCtrl.text.trim();
      await auth.register(
        email: email,
        password: password,
        displayName: name.isEmpty ? email : name,
      );
    } else {
      await auth.login(email, password);
    }
  }
}
