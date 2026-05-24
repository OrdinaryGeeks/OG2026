import 'package:flutter/material.dart';
import '../services/app_lock_service.dart';

/// Stands in front of the rest of the app when a PIN is set. Tries biometric
/// first if the user opted in; falls back to a 4-digit PIN pad. The callback
/// fires only after a successful unlock — the calling widget then rebuilds
/// to show the document list.
class AppLockScreen extends StatefulWidget {
  const AppLockScreen({
    super.key,
    required this.lock,
    required this.onUnlocked,
  });

  final AppLockService lock;
  final VoidCallback onUnlocked;

  @override
  State<AppLockScreen> createState() => _AppLockScreenState();
}

class _AppLockScreenState extends State<AppLockScreen> {
  String _pin = '';
  String? _error;
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    // Don't auto-prompt biometric on the first frame — wait until the
    // widget is mounted so an immediate "Cancel" tap doesn't race the
    // unlock callback.
    WidgetsBinding.instance.addPostFrameCallback((_) => _tryBiometric());
  }

  Future<void> _tryBiometric() async {
    if (!await widget.lock.isBiometricEnabled()) return;
    if (!await widget.lock.biometricAvailable()) return;
    final ok = await widget.lock.authenticateBiometric();
    if (ok && mounted) widget.onUnlocked();
  }

  Future<void> _onDigit(String d) async {
    if (_busy) return;
    setState(() {
      _error = null;
      _pin = (_pin + d).substring(0, _pin.length + 1 > 6 ? 6 : _pin.length + 1);
    });
    if (_pin.length >= 4) {
      setState(() => _busy = true);
      final ok = await widget.lock.verifyPin(_pin);
      if (!mounted) return;
      if (ok) {
        widget.onUnlocked();
      } else {
        setState(() {
          _error = 'Wrong PIN';
          _pin = '';
          _busy = false;
        });
      }
    }
  }

  void _backspace() {
    if (_busy || _pin.isEmpty) return;
    setState(() => _pin = _pin.substring(0, _pin.length - 1));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: Center(
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              const Icon(Icons.lock_outline, size: 64),
              const SizedBox(height: 16),
              const Text('Enter PIN', style: TextStyle(fontSize: 18)),
              const SizedBox(height: 16),
              _PinDots(length: _pin.length),
              if (_error != null) ...[
                const SizedBox(height: 12),
                Text(_error!, style: const TextStyle(color: Colors.red)),
              ],
              const SizedBox(height: 24),
              _PinKeypad(onDigit: _onDigit, onBackspace: _backspace),
              const SizedBox(height: 16),
              TextButton.icon(
                onPressed: _tryBiometric,
                icon: const Icon(Icons.fingerprint),
                label: const Text('Use biometric'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _PinDots extends StatelessWidget {
  const _PinDots({required this.length});
  final int length;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: List.generate(6, (i) {
        final filled = i < length;
        return Container(
          margin: const EdgeInsets.symmetric(horizontal: 6),
          width: 14,
          height: 14,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            color: filled ? Theme.of(context).colorScheme.primary : Colors.transparent,
            border: Border.all(color: Theme.of(context).colorScheme.primary, width: 1.5),
          ),
        );
      }),
    );
  }
}

class _PinKeypad extends StatelessWidget {
  const _PinKeypad({required this.onDigit, required this.onBackspace});
  final void Function(String) onDigit;
  final VoidCallback onBackspace;

  @override
  Widget build(BuildContext context) {
    Widget key(String label, VoidCallback? onTap) => SizedBox(
          width: 72,
          height: 72,
          child: TextButton(
            onPressed: onTap,
            child: Text(label, style: const TextStyle(fontSize: 22)),
          ),
        );
    return Column(
      children: [
        for (final row in const [['1','2','3'], ['4','5','6'], ['7','8','9']])
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [for (final d in row) key(d, () => onDigit(d))],
          ),
        Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const SizedBox(width: 72, height: 72),
            key('0', () => onDigit('0')),
            SizedBox(
              width: 72,
              height: 72,
              child: IconButton(
                icon: const Icon(Icons.backspace_outlined),
                onPressed: onBackspace,
              ),
            ),
          ],
        ),
      ],
    );
  }
}
