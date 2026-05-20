import 'package:flutter/material.dart';
import 'api_client.dart';
import 'api_models.dart';
import 'theme.dart';
import 'widgets.dart';

/// Reusable auth screen used by both client_app and vendor_app.
/// On success calls [onAuthenticated] with the resulting user.
class AuthScreen extends StatefulWidget {
  final AtelierApi api;
  final String roleLabel;        // e.g. "Client" or "Vendor"
  final String role;             // 'client' | 'vendor'
  final void Function(AuthUser user) onAuthenticated;

  const AuthScreen({
    super.key,
    required this.api,
    required this.roleLabel,
    required this.role,
    required this.onAuthenticated,
  });

  @override
  State<AuthScreen> createState() => _AuthScreenState();
}

class _AuthScreenState extends State<AuthScreen> {
  final _email = TextEditingController();
  final _password = TextEditingController();
  final _name = TextEditingController();
  bool _registering = false;
  bool _submitting = false;
  String? _error;

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    _name.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    setState(() {
      _submitting = true;
      _error = null;
    });
    try {
      AuthResult result;
      if (_registering) {
        result = await widget.api.register(
          email: _email.text.trim(),
          displayName: _name.text.trim(),
          password: _password.text,
          role: widget.role,
        );
      } else {
        result = await widget.api.login(_email.text.trim(), _password.text);
      }
      // Vendor app should reject client logins and vice versa.
      if (widget.role == 'vendor' && !result.user.isVendor) {
        await widget.api.logout();
        throw ApiException(403, 'This account is not a vendor.');
      }
      widget.onAuthenticated(result.user);
    } on ApiException catch (e) {
      setState(() => _error = e.message);
    } catch (e) {
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.fromLTRB(28, 40, 28, 40),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  Text('◐', style: AppTheme.serif(size: 32)),
                  const SizedBox(width: 10),
                  Text(
                    'Atelier',
                    style: AppTheme.serif(size: 30, letterSpacing: -0.4),
                  ),
                  const SizedBox(width: 12),
                  Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 8, vertical: 3),
                    decoration:
                        BoxDecoration(border: Border.all(color: AppTheme.ink)),
                    child: Text(
                      widget.roleLabel.toUpperCase(),
                      style: AppTheme.mono(
                        size: 9,
                        color: AppTheme.ink,
                        letterSpacing: 1.5,
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 40),
              RichText(
                text: TextSpan(
                  style: AppTheme.serif(
                    size: 38,
                    weight: FontWeight.w300,
                    letterSpacing: -1.0,
                    height: 1.05,
                  ),
                  children: [
                    TextSpan(text: _registering ? 'Begin a ' : 'Welcome '),
                    TextSpan(
                      text: _registering ? 'membership.' : 'back.',
                      style: AppTheme.serif(
                        size: 38,
                        style: FontStyle.italic,
                        color: AppTheme.inkSoft,
                        letterSpacing: -1.0,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 28),
              if (_registering) ...[
                _label('Display name'),
                _input(_name, hint: 'How you sign your work'),
                const SizedBox(height: 18),
              ],
              _label('Email'),
              _input(_email,
                  hint: 'you@studio.com',
                  keyboard: TextInputType.emailAddress),
              const SizedBox(height: 18),
              _label('Password'),
              _input(_password, hint: 'At least 8 characters', obscure: true),
              if (_error != null) ...[
                const SizedBox(height: 16),
                Container(
                  padding: const EdgeInsets.all(12),
                  color: AppTheme.declinedBg,
                  child: Text(
                    _error!,
                    style: AppTheme.sans(
                      size: 12,
                      color: AppTheme.declinedText,
                    ),
                  ),
                ),
              ],
              const SizedBox(height: 24),
              PrimaryButton(
                label: _submitting
                    ? 'One moment…'
                    : (_registering ? 'Create account' : 'Sign in'),
                onPressed: _submitting ? null : _submit,
                expand: true,
              ),
              const SizedBox(height: 14),
              TextButton(
                onPressed: _submitting
                    ? null
                    : () => setState(() => _registering = !_registering),
                child: Text(
                  _registering
                      ? 'Already have an account? Sign in.'
                      : 'New here? Create an account.',
                  style: AppTheme.sans(
                    size: 13,
                    color: AppTheme.inkSoft,
                  ),
                ),
              ),
              const SizedBox(height: 32),
              Container(
                padding: const EdgeInsets.all(16),
                color: AppTheme.creamDeep,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'DEMO ACCOUNTS',
                      style: AppTheme.mono(size: 9, letterSpacing: 1.5),
                    ),
                    const SizedBox(height: 6),
                    Text(
                      widget.role == 'vendor'
                          ? 'atticus@atelier.test · atelier'
                          : 'demo.client@atelier.test · atelier',
                      style: AppTheme.mono(size: 11),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _label(String text) => Padding(
        padding: const EdgeInsets.only(bottom: 6),
        child: Text(
          text.toUpperCase(),
          style: AppTheme.mono(size: 10, letterSpacing: 1.4),
        ),
      );

  Widget _input(
    TextEditingController c, {
    String? hint,
    TextInputType? keyboard,
    bool obscure = false,
  }) {
    return Container(
      decoration: BoxDecoration(
        color: Colors.white,
        border: Border.all(color: AppTheme.ink),
      ),
      padding: const EdgeInsets.symmetric(horizontal: 14),
      child: TextField(
        controller: c,
        keyboardType: keyboard,
        obscureText: obscure,
        style: AppTheme.sans(size: 14),
        decoration: InputDecoration(
          border: InputBorder.none,
          hintText: hint,
          hintStyle: AppTheme.sans(size: 14, color: AppTheme.muted),
          contentPadding: const EdgeInsets.symmetric(vertical: 16),
        ),
      ),
    );
  }
}
