import 'package:flutter/material.dart';

import '../services/api_service.dart';

/// Lets the user configure the API base URL, sign up, or log in.
/// Once authenticated this screen pops back to whatever pushed it.
class LoginScreen extends StatefulWidget {
  const LoginScreen({super.key});

  @override
  State<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends State<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _baseUrl = TextEditingController();
  final _email = TextEditingController();
  final _password = TextEditingController();
  final _displayName = TextEditingController();

  bool _isRegister = false;
  bool _busy = false;
  bool _showAdvanced = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _baseUrl.text = ApiService.instance.baseUrl;
    if (ApiService.instance.auth?.email != null) {
      _email.text = ApiService.instance.auth!.email;
    }
  }

  @override
  void dispose() {
    _baseUrl.dispose();
    _email.dispose();
    _password.dispose();
    _displayName.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    final api = ApiService.instance;
    if (_baseUrl.text.trim() != api.baseUrl) {
      await api.setBaseUrl(_baseUrl.text.trim());
    }

    final res = _isRegister
        ? await api.register(
            email: _email.text.trim(),
            password: _password.text,
            displayName: _displayName.text.trim().isEmpty
                ? null
                : _displayName.text.trim(),
          )
        : await api.login(
            email: _email.text.trim(),
            password: _password.text,
          );

    if (!mounted) return;
    setState(() => _busy = false);
    if (res.success) {
      Navigator.pop(context, true);
    } else {
      setState(() => _error = res.error);
    }
  }

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Scaffold(
      appBar: AppBar(title: Text(_isRegister ? 'Create Account' : 'Sign In')),
      body: AbsorbPointer(
        absorbing: _busy,
        child: Form(
          key: _formKey,
          child: ListView(
            padding: const EdgeInsets.all(16),
            children: [
              Card(
                color: cs.primaryContainer.withOpacity(0.4),
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Icon(Icons.cloud, color: cs.primary),
                          const SizedBox(width: 8),
                          const Text(
                            'Cloud Nutrition Sync',
                            style: TextStyle(
                                fontWeight: FontWeight.bold, fontSize: 16),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      const Text(
                        'Sign in to your Transformative Life server to '
                        'download the curated nutrition database, '
                        'back up your personal foods, and access them from '
                        'multiple devices.',
                        style: TextStyle(fontSize: 13),
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 16),

              if (_isRegister) ...[
                TextFormField(
                  controller: _displayName,
                  decoration: const InputDecoration(
                    labelText: 'Display Name (optional)',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.person),
                  ),
                ),
                const SizedBox(height: 12),
              ],

              TextFormField(
                controller: _email,
                decoration: const InputDecoration(
                  labelText: 'Email',
                  border: OutlineInputBorder(),
                  prefixIcon: Icon(Icons.email),
                ),
                keyboardType: TextInputType.emailAddress,
                autofillHints: const [AutofillHints.email],
                validator: (v) {
                  if (v == null || v.trim().isEmpty) return 'Required';
                  if (!v.contains('@')) return 'Enter a valid email';
                  return null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _password,
                obscureText: true,
                decoration: const InputDecoration(
                  labelText: 'Password',
                  border: OutlineInputBorder(),
                  prefixIcon: Icon(Icons.lock),
                ),
                autofillHints: _isRegister
                    ? const [AutofillHints.newPassword]
                    : const [AutofillHints.password],
                validator: (v) {
                  if (v == null || v.isEmpty) return 'Required';
                  if (_isRegister && v.length < 8) {
                    return 'At least 8 characters';
                  }
                  return null;
                },
              ),
              const SizedBox(height: 16),

              if (_error != null)
                Padding(
                  padding: const EdgeInsets.only(bottom: 12),
                  child: Container(
                    padding: const EdgeInsets.all(10),
                    decoration: BoxDecoration(
                      color: cs.errorContainer,
                      borderRadius: BorderRadius.circular(8),
                    ),
                    child: Row(
                      children: [
                        Icon(Icons.error_outline,
                            color: cs.onErrorContainer, size: 18),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text(_error!,
                              style: TextStyle(
                                  color: cs.onErrorContainer,
                                  fontSize: 13)),
                        ),
                      ],
                    ),
                  ),
                ),

              FilledButton(
                onPressed: _busy ? null : _submit,
                style: FilledButton.styleFrom(
                  minimumSize: const Size(double.infinity, 48),
                ),
                child: _busy
                    ? const SizedBox(
                        width: 20,
                        height: 20,
                        child: CircularProgressIndicator(
                            strokeWidth: 2, color: Colors.white))
                    : Text(_isRegister ? 'Create Account' : 'Sign In'),
              ),
              const SizedBox(height: 8),
              TextButton(
                onPressed: _busy
                    ? null
                    : () => setState(() {
                          _isRegister = !_isRegister;
                          _error = null;
                        }),
                child: Text(_isRegister
                    ? 'Already have an account? Sign in'
                    : "Don't have an account? Create one"),
              ),
              const SizedBox(height: 8),
              TextButton.icon(
                onPressed: _busy
                    ? null
                    : () =>
                        setState(() => _showAdvanced = !_showAdvanced),
                icon: Icon(_showAdvanced
                    ? Icons.expand_less
                    : Icons.expand_more),
                label: const Text('Advanced'),
              ),
              if (_showAdvanced) ...[
                const SizedBox(height: 8),
                TextFormField(
                  controller: _baseUrl,
                  decoration: const InputDecoration(
                    labelText: 'API Base URL',
                    hintText: 'https://api.yoursite.com',
                    helperText:
                        'Only change this if pointing at a staging or '
                        'self-hosted server.',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.dns),
                  ),
                  keyboardType: TextInputType.url,
                  validator: (v) {
                    if (!_showAdvanced) return null;
                    if (v == null || v.trim().isEmpty) return 'Required';
                    return (Uri.tryParse(v.trim())?.hasAbsolutePath ?? false)
                        ? null
                        : 'Enter a full URL';
                  },
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
