import 'package:flutter/material.dart';
import 'package:ordinarygeeks_auth/ordinarygeeks_auth.dart';
import '../services/app_lock_service.dart';

class SettingsScreen extends StatefulWidget {
  const SettingsScreen({
    super.key,
    required this.auth,
    required this.lock,
    required this.onSignedOut,
  });

  final AuthClient auth;
  final AppLockService lock;
  final VoidCallback onSignedOut;

  @override
  State<SettingsScreen> createState() => _SettingsScreenState();
}

class _SettingsScreenState extends State<SettingsScreen> {
  bool _pinSet = false;
  bool _biometricSupported = false;
  bool _biometricEnabled = false;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    final pin = await widget.lock.isPinSet();
    final bs = await widget.lock.biometricAvailable();
    final be = await widget.lock.isBiometricEnabled();
    if (mounted) {
      setState(() {
        _pinSet = pin;
        _biometricSupported = bs;
        _biometricEnabled = be;
      });
    }
  }

  Future<void> _setPin() async {
    final ctrl = TextEditingController();
    final ctrl2 = TextEditingController();
    final result = await showDialog<String>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Set a PIN'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: ctrl,
              keyboardType: TextInputType.number,
              obscureText: true,
              decoration: const InputDecoration(labelText: 'PIN (4–6 digits)'),
            ),
            TextField(
              controller: ctrl2,
              keyboardType: TextInputType.number,
              obscureText: true,
              decoration: const InputDecoration(labelText: 'Confirm PIN'),
            ),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel')),
          FilledButton(
            onPressed: () {
              if (ctrl.text.length < 4 || ctrl.text.length > 6) return;
              if (ctrl.text != ctrl2.text) return;
              Navigator.pop(context, ctrl.text);
            },
            child: const Text('Save'),
          ),
        ],
      ),
    );
    if (result == null) return;
    await widget.lock.setPin(result);
    await _refresh();
  }

  Future<void> _clearPin() async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Remove PIN?'),
        content: const Text('The app will no longer be locked when you reopen it.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Remove')),
        ],
      ),
    );
    if (ok != true) return;
    await widget.lock.clearPin();
    await _refresh();
  }

  Future<void> _toggleBiometric(bool v) async {
    if (v && !_pinSet) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Set a PIN first — biometric is layered on top of it.')),
      );
      return;
    }
    await widget.lock.setBiometricEnabled(v);
    await _refresh();
  }

  Future<void> _signOut() async {
    await widget.auth.signOut();
    if (mounted) widget.onSignedOut();
  }

  @override
  Widget build(BuildContext context) {
    final user = widget.auth.current?.user;
    return Scaffold(
      appBar: AppBar(title: const Text('Settings')),
      body: ListView(
        children: [
          if (user != null) ListTile(
            leading: const Icon(Icons.account_circle_outlined),
            title: Text(user.displayName),
            subtitle: Text(user.email),
          ),
          const Divider(),
          ListTile(
            leading: const Icon(Icons.pin_outlined),
            title: const Text('App PIN'),
            subtitle: Text(_pinSet ? 'A PIN is set' : 'No PIN — anyone with your phone can open the app'),
            trailing: _pinSet
                ? TextButton(onPressed: _clearPin, child: const Text('Remove'))
                : FilledButton(onPressed: _setPin, child: const Text('Set PIN')),
          ),
          SwitchListTile(
            secondary: const Icon(Icons.fingerprint),
            title: const Text('Unlock with biometrics'),
            subtitle: Text(_biometricSupported
                ? 'Use Face ID / fingerprint instead of typing the PIN'
                : 'No biometric hardware detected on this device'),
            value: _biometricEnabled,
            onChanged: _biometricSupported ? _toggleBiometric : null,
          ),
          const Divider(),
          ListTile(
            leading: const Icon(Icons.logout),
            title: const Text('Sign out'),
            onTap: _signOut,
          ),
        ],
      ),
    );
  }
}
