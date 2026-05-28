import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../store/grillcook_store.dart';
import '../services/cook_alarm_service.dart';
import '../widgets/inputs.dart';
import '../widgets/method_dropdown.dart';
import 'cook_active.dart';

/// Cook Now tab + push-target for jumping into a specific session.
///
/// Decision tree:
///   - [initialSessionId] supplied → show the live panel for that session.
///   - else 1 active cook         → show its live panel.
///   - else 2+ active cooks       → show picker (+ "start another" button).
///   - else (no active)           → show start panel.
class CookPage extends StatefulWidget {
  const CookPage({super.key, this.initialSessionId});
  final String? initialSessionId;

  @override
  State<CookPage> createState() => _CookPageState();
}

class _CookPageState extends State<CookPage> {
  /// When the user taps "start another" from the picker, override the
  /// auto-jump-to-only-active logic until they explicitly start a new cook.
  bool _forceStart = false;

  @override
  Widget build(BuildContext context) {
    final store = context.watch<GrillCookStore>();
    final active = store.activeSessions;

    // Push-target case — caller supplied an id.
    if (widget.initialSessionId != null) {
      final s = store.findSession(widget.initialSessionId!);
      if (s == null) {
        return _LoadingOrMissing(store: store);
      }
      return CookActivePanel(session: s);
    }

    if (active.length == 1 && !_forceStart) {
      return CookActivePanel(session: active.first);
    }

    if (active.length >= 2 && !_forceStart) {
      return _ActivePicker(
        active: active,
        onStartAnother: () => setState(() => _forceStart = true),
      );
    }

    return _StartPanel(
      onStarted: () {
        // Don't push the live panel — we just rebuild and `active.length == 1`
        // will render it in place. Pushing would stack two live panels when
        // the user pops back.
        setState(() => _forceStart = false);
      },
    );
  }
}

class _LoadingOrMissing extends StatelessWidget {
  const _LoadingOrMissing({required this.store});
  final GrillCookStore store;
  @override
  Widget build(BuildContext context) {
    if (store.loadingSessions) return const Center(child: CircularProgressIndicator());
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(mainAxisSize: MainAxisSize.min, children: [
          const Text('Session not found.'),
          TextButton(onPressed: store.refreshSessions, child: const Text('Refresh')),
        ]),
      ),
    );
  }
}

// ── Active picker (2+ active sessions) ──────────────────────────────────────

class _ActivePicker extends StatelessWidget {
  const _ActivePicker({required this.active, required this.onStartAnother});
  final List<CookSession> active;
  final VoidCallback onStartAnother;

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text('You have ${active.length} cooks in progress',
            style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          ...active.map((s) => Card(
            child: ListTile(
              leading: const Icon(Icons.outdoor_grill, color: Color(0xffe65100)),
              title: Text(s.title),
              subtitle: Text(methodLabel(s.method)),
              onTap: () => Navigator.of(context).push(
                MaterialPageRoute(builder: (_) => CookActivePanel(session: s)),
              ),
            ),
          )),
          const SizedBox(height: 16),
          OutlinedButton.icon(
            onPressed: onStartAnother,
            icon: const Icon(Icons.add),
            label: const Text('Start another cook'),
          ),
        ],
      ),
    );
  }
}

// ── Start panel (no active sessions) ────────────────────────────────────────

class _StartPanel extends StatefulWidget {
  const _StartPanel({required this.onStarted});
  final VoidCallback onStarted;
  @override
  State<_StartPanel> createState() => _StartPanelState();
}

class _StartPanelState extends State<_StartPanel> {
  KnowledgeEntry? _picked;

  final _food   = TextEditingController();
  final _cut    = TextEditingController();
  final _temp   = TextEditingController();
  final _time   = TextEditingController();
  final _intern = TextEditingController();
  final _notes  = TextEditingController();
  CookingMethod _method = CookingMethod.grill;

  bool _busy = false;
  CookingMethod? _quickFilter;

  void _seedFromEntry(KnowledgeEntry e) {
    setState(() {
      _picked = e;
      _food.text   = e.food;
      _cut.text    = e.cut ?? '';
      _temp.text   = e.tempF?.toString() ?? '';
      _time.text   = e.timeMinutes?.toString() ?? '';
      _intern.text = e.internalTargetF?.toString() ?? '';
      _method      = e.method;
    });
  }

  @override
  void dispose() {
    _food.dispose(); _cut.dispose(); _temp.dispose();
    _time.dispose(); _intern.dispose(); _notes.dispose();
    super.dispose();
  }

  Future<void> _start() async {
    final food = _food.text.trim();
    if (food.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Food is required.')));
      return;
    }
    int? parseInt(String s) => s.trim().isEmpty ? null : int.tryParse(s.trim());

    setState(() => _busy = true);
    final store = context.read<GrillCookStore>();
    try {
      final created = await store.startSession(StartCookSessionRequest(
        knowledgeEntryId: _picked?.id,
        food: food,
        cut: _cut.text.trim().isEmpty ? null : _cut.text.trim(),
        method: _method,
        targetTimeMinutes: parseInt(_time.text),
        targetTempF:       parseInt(_temp.text),
        targetInternalF:   parseInt(_intern.text),
        notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
      ));

      // Schedule the alarm immediately. The Active panel will reschedule on
      // edits — this initial call covers the case where the user starts and
      // never opens the live panel (walks away, screen lock).
      if (created.targetTimeMinutes != null && created.targetTimeMinutes! > 0) {
        await CookAlarmService.instance.scheduleAlarm(
          sessionId: created.id,
          title: 'Cook target reached',
          body: '${created.title} hit ${created.targetTimeMinutes} min.',
          whenLocal: created.startedAt
            .toLocal()
            .add(Duration(minutes: created.targetTimeMinutes!)),
        );
      }
      if (mounted) widget.onStarted();
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final entries = context.watch<GrillCookStore>().entries;
    final filtered = (_quickFilter == null
      ? entries
      : entries.where((e) => e.method == _quickFilter).toList())
      .take(12).toList();

    return SafeArea(
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // ── Quick picks ──
          Text('Quick picks', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            child: Row(children: [
              for (final m in [null, CookingMethod.grill, CookingMethod.oven, CookingMethod.stove])
                Padding(
                  padding: const EdgeInsets.only(right: 6),
                  child: ChoiceChip(
                    label: Text(m == null ? 'All' : methodLabel(m)),
                    selected: _quickFilter == m,
                    onSelected: (_) => setState(() => _quickFilter = m),
                  ),
                ),
            ]),
          ),
          const SizedBox(height: 8),
          if (filtered.isEmpty)
            const Padding(
              padding: EdgeInsets.symmetric(vertical: 8),
              child: Text('No cards in the library yet. Improvise below.',
                style: TextStyle(color: Colors.grey)),
            ),
          ...filtered.map((e) => Card(
            margin: const EdgeInsets.symmetric(vertical: 2),
            color: _picked?.id == e.id
              ? Theme.of(context).colorScheme.secondaryContainer
              : null,
            child: ListTile(
              dense: true,
              title: Text(e.title, maxLines: 1, overflow: TextOverflow.ellipsis),
              subtitle: Text([
                methodLabel(e.method),
                if (e.tempF != null) '${e.tempF}°F',
                if (e.timeMinutes != null) fmtMinutes(e.timeMinutes),
              ].join(' · ')),
              trailing: e.source == KnowledgeSource.user
                ? const Icon(Icons.person, size: 18, color: Color(0xffe65100))
                : const Icon(Icons.verified, size: 18, color: Colors.green),
              onTap: () => _seedFromEntry(e),
            ),
          )),

          const SizedBox(height: 16),
          Text('Start a cook', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),

          if (_picked != null)
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Container(
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.surfaceContainerHigh,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Row(children: [
                  const Icon(Icons.info_outline, size: 18),
                  const SizedBox(width: 6),
                  Expanded(child: Text('Starting from ${_picked!.title}',
                    style: const TextStyle(fontSize: 12))),
                  TextButton(
                    onPressed: () => setState(() => _picked = null),
                    child: const Text('Clear'),
                  ),
                ]),
              ),
            ),

          LabeledTextField(label: 'Food', controller: _food, hint: 'e.g. Chicken'),
          const SizedBox(height: 12),
          LabeledTextField(label: 'Cut / form', controller: _cut, hint: 'e.g. Breast, boneless'),
          const SizedBox(height: 12),
          MethodDropdown(value: _method, onChanged: (v) => setState(() => _method = v)),
          const SizedBox(height: 12),
          Row(children: [
            Expanded(child: IntField(label: 'Target time', controller: _time, suffix: 'min')),
            const SizedBox(width: 8),
            Expanded(child: IntField(label: 'Target temp', controller: _temp, suffix: '°F')),
          ]),
          const SizedBox(height: 12),
          IntField(label: 'Internal target', controller: _intern, suffix: '°F'),
          const SizedBox(height: 12),
          LabeledTextField(label: 'Notes (optional)', controller: _notes, maxLines: 2),
          const SizedBox(height: 16),
          FilledButton.icon(
            onPressed: _busy ? null : _start,
            icon: const Icon(Icons.play_arrow),
            label: Text(_busy ? 'Starting…' : 'Start cooking'),
            style: FilledButton.styleFrom(
              minimumSize: const Size.fromHeight(48),
              backgroundColor: const Color(0xffe65100),
            ),
          ),
        ],
      ),
    );
  }
}
