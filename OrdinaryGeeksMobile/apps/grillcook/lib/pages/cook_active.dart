import 'dart:async';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:wakelock_plus/wakelock_plus.dart';
import '../models/format.dart';
import '../models/models.dart';
import '../services/cook_alarm_service.dart';
import '../store/grillcook_store.dart';
import '../widgets/inputs.dart';

/// Live (or completed) session detail. This is the single most important
/// surface in the app — you're standing at the grill with greasy hands and
/// you need:
///   - To see at a glance how close you are to target time.
///   - To log an internal-temp reading with one tap (quick-temp chips).
///   - A loud notification when target time hits, even with the screen off.
///   - The screen to NOT lock while a cook is live.
///
/// All the above is wired in here. The store does the network; this widget
/// owns the timer, the wakelock lifecycle, and the alarm scheduling.
class CookActivePanel extends StatefulWidget {
  const CookActivePanel({super.key, required this.session});
  final CookSession session;

  @override
  State<CookActivePanel> createState() => _CookActivePanelState();
}

class _CookActivePanelState extends State<CookActivePanel> {
  // ── Live clock ──
  Timer? _ticker;
  int _elapsedSec = 0;

  // ── Local edits (synced via debounced PATCH) ──
  late TextEditingController _actualTemp;
  late TextEditingController _actualInternal;
  late TextEditingController _notes;
  late TextEditingController _targetTime;
  late TextEditingController _targetTemp;
  late TextEditingController _targetInternal;
  late CookingMethod _method;

  bool _editTargets = false;
  bool _keepScreenOn = true;

  // ── Save lifecycle ──
  Timer? _saveDebounce;
  _SaveState _saveState = _SaveState.idle;
  String? _saveError;

  // Track which session this widget is bound to so we don't accidentally
  // re-init state when the underlying object updates in place.
  late String _boundId;

  @override
  void initState() {
    super.initState();
    _bind(widget.session);
    _startTicker();
    _applyWakelock();
  }

  void _bind(CookSession s) {
    _boundId = s.id;
    _actualTemp     = TextEditingController(text: s.actualTempF?.toString() ?? '');
    _actualInternal = TextEditingController(text: s.actualInternalF?.toString() ?? '');
    _notes          = TextEditingController(text: s.notes ?? '');
    _targetTime     = TextEditingController(text: s.targetTimeMinutes?.toString() ?? '');
    _targetTemp     = TextEditingController(text: s.targetTempF?.toString() ?? '');
    _targetInternal = TextEditingController(text: s.targetInternalF?.toString() ?? '');
    _method         = s.method;
  }

  void _startTicker() {
    _ticker?.cancel();
    final tick = () {
      if (!mounted) return;
      final s = _currentSession();
      if (s == null) return;
      if (s.endedAt != null) {
        setState(() => _elapsedSec = s.endedAt!.difference(s.startedAt).inSeconds);
        _ticker?.cancel();
        return;
      }
      setState(() {
        _elapsedSec = DateTime.now().difference(s.startedAt).inSeconds;
      });
    };
    tick(); // initial
    _ticker = Timer.periodic(const Duration(seconds: 1), (_) => tick());
  }

  void _applyWakelock() {
    final s = _currentSession();
    final shouldKeep = _keepScreenOn && s != null && s.endedAt == null;
    // Wakelock plugin is a no-op on platforms where it isn't supported.
    WakelockPlus.toggle(enable: shouldKeep);
  }

  CookSession? _currentSession() => context.read<GrillCookStore>().findSession(_boundId);

  @override
  void dispose() {
    _ticker?.cancel();
    _saveDebounce?.cancel();
    // Always release the wakelock when leaving the screen.
    WakelockPlus.disable();
    _actualTemp.dispose();
    _actualInternal.dispose();
    _notes.dispose();
    _targetTime.dispose();
    _targetTemp.dispose();
    _targetInternal.dispose();
    super.dispose();
  }

  // ── Debounced save ──
  void _scheduleSave() {
    final s = _currentSession();
    if (s == null || s.endedAt != null) return;
    _saveDebounce?.cancel();
    _saveDebounce = Timer(const Duration(milliseconds: 1500), _commitSave);
  }

  int? _parseInt(String s) => s.trim().isEmpty ? null : int.tryParse(s.trim());

  Future<void> _commitSave({bool reschedAlarm = true}) async {
    final s = _currentSession();
    if (s == null || s.endedAt != null) return;

    setState(() { _saveState = _SaveState.saving; _saveError = null; });
    try {
      final req = UpdateCookSessionRequest(
        method: _method != s.method ? _method : null,
        targetTimeMinutes: _parseInt(_targetTime.text),
        targetTempF:       _parseInt(_targetTemp.text),
        targetInternalF:   _parseInt(_targetInternal.text),
        actualTempF:       _parseInt(_actualTemp.text),
        actualInternalF:   _parseInt(_actualInternal.text),
        notes:             _notes.text.isEmpty ? null : _notes.text,
      );
      await context.read<GrillCookStore>().patchSession(s.id, req);
      if (!mounted) return;
      setState(() => _saveState = _SaveState.saved);

      // If the target time changed, reschedule the alarm.
      if (reschedAlarm) {
        final newTarget = _parseInt(_targetTime.text);
        if (newTarget != null && newTarget > 0) {
          await CookAlarmService.instance.scheduleAlarm(
            sessionId: s.id,
            title: 'Cook target reached',
            body: '${s.title} hit $newTarget min.',
            whenLocal: s.startedAt.toLocal().add(Duration(minutes: newTarget)),
          );
        } else {
          await CookAlarmService.instance.cancelAlarm(s.id);
        }
      }
    } catch (e) {
      if (!mounted) return;
      setState(() { _saveState = _SaveState.error; _saveError = e.toString(); });
    }
  }

  // ── Quick-temp chip handler ──
  void _setQuickInternal(int f) {
    _actualInternal.text = f.toString();
    // Skip the debounce — when the user taps a chip, save right away.
    _saveDebounce?.cancel();
    _commitSave();
  }

  // ── Mark done ──
  Future<void> _markDone() async {
    final s = _currentSession();
    if (s == null) return;
    final ok = await showDialog<bool>(
      context: context,
      builder: (c) => AlertDialog(
        title: const Text('Mark this cook done?'),
        content: Text('Elapsed: ${fmtClock(_elapsedSec)}'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(c, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(c, true), child: const Text('Mark done')),
        ],
      ),
    );
    if (ok != true || !mounted) return;

    // Flush any pending edit first, but skip alarm rescheduling — we're
    // about to cancel it anyway.
    _saveDebounce?.cancel();

    try {
      final ended = await context.read<GrillCookStore>().endSession(s.id, EndCookSessionRequest(
        actualTimeMinutes: (_elapsedSec / 60).round().clamp(1, 1000000),
        actualTempF:       _parseInt(_actualTemp.text),
        actualInternalF:   _parseInt(_actualInternal.text),
        notes:             _notes.text.isEmpty ? null : _notes.text,
      ));
      await CookAlarmService.instance.cancelAlarm(s.id);
      _ticker?.cancel();
      WakelockPlus.disable();
      if (!mounted) return;
      // Fire the post-cook prompt.
      await _showPostCookPrompt(ended);
      if (!mounted) return;
      Navigator.of(context).maybePop();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
      }
    }
  }

  Future<void> _showPostCookPrompt(CookSession ended) async {
    final store = context.read<GrillCookStore>();
    final linked = ended.knowledgeEntryId != null
      ? store.findEntry(ended.knowledgeEntryId!)
      : null;
    final canUpdate = linked != null && linked.source == KnowledgeSource.user;

    final choice = await showModalBottomSheet<_PostCookChoice>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _PostCookSheet(session: ended, canUpdate: canUpdate, linkedTitle: linked?.title),
    );
    if (choice == null || choice == _PostCookChoice.dismiss || !mounted) return;

    final req = KnowledgeWriteRequest(
      food:   ended.food,
      cut:    ended.cut,
      method: ended.method,
      tempF:  ended.actualTempF ?? ended.targetTempF,
      timeMinutes: ended.actualTimeMinutes ?? ended.targetTimeMinutes,
      timeUnit: 'total',
      internalTargetF: ended.actualInternalF ?? ended.targetInternalF,
      notes: ended.notes,
    );

    try {
      if (choice == _PostCookChoice.update && linked != null) {
        await store.updateEntry(linked.id, req);
        if (mounted) ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Card updated.')));
      } else {
        await store.addEntry(req);
        if (mounted) ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Saved as new card.')));
      }
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  // ── UI ────────────────────────────────────────────────────────────────────

  @override
  Widget build(BuildContext context) {
    // Re-read from the store so an external refresh updates targets etc.
    final s = context.watch<GrillCookStore>().findSession(_boundId) ?? widget.session;
    final isLive = s.endedAt == null;
    final targetSec = (s.targetTimeMinutes ?? 0) * 60;

    // Color tier
    Color tierColor;
    String tierLabel;
    if (targetSec <= 0) {
      tierColor = Theme.of(context).colorScheme.onSurfaceVariant;
      tierLabel = 'No target set';
    } else if (_elapsedSec >= targetSec) {
      tierColor = const Color(0xffc62828);   // red — past target
      tierLabel = 'Past target — check it';
    } else if (_elapsedSec / targetSec >= 0.85) {
      tierColor = const Color(0xffef6c00);   // amber — approaching
      tierLabel = 'Approaching target';
    } else {
      tierColor = const Color(0xff2e7d32);   // green — on track
      tierLabel = 'On track';
    }

    final remainingSec = targetSec > 0 ? targetSec - _elapsedSec : 0;
    final progress = targetSec > 0
      ? (_elapsedSec / targetSec).clamp(0.0, 1.0)
      : 0.0;

    return Scaffold(
      appBar: AppBar(
        title: Text(s.title, overflow: TextOverflow.ellipsis),
        actions: [
          _SaveBadge(state: _saveState, error: _saveError),
          if (isLive)
            IconButton(
              tooltip: _keepScreenOn ? 'Screen lock: off' : 'Screen lock: on',
              icon: Icon(_keepScreenOn ? Icons.brightness_high : Icons.brightness_4),
              onPressed: () {
                setState(() => _keepScreenOn = !_keepScreenOn);
                _applyWakelock();
              },
            ),
        ],
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            // ── Big clock ──
            Center(
              child: Column(children: [
                Text('ELAPSED',
                  style: TextStyle(letterSpacing: 1, color: Colors.grey.shade600, fontSize: 12)),
                const SizedBox(height: 4),
                Text(
                  fmtClock(_elapsedSec),
                  style: TextStyle(
                    fontSize: 60,
                    fontWeight: FontWeight.w800,
                    fontFeatures: const [FontFeature.tabularFigures()],
                    color: tierColor,
                    height: 1,
                  ),
                ),
                const SizedBox(height: 8),
                if (targetSec > 0)
                  Text(
                    remainingSec >= 0
                      ? '${fmtClock(remainingSec)} until target'
                      : '${fmtClock(-remainingSec)} past target',
                    style: TextStyle(color: tierColor, fontWeight: FontWeight.w600),
                  )
                else
                  Text('Counting up only', style: TextStyle(color: Colors.grey.shade600)),
                if (targetSec > 0) ...[
                  const SizedBox(height: 8),
                  ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: LinearProgressIndicator(
                      value: progress,
                      minHeight: 10,
                      backgroundColor: Colors.grey.shade200,
                      valueColor: AlwaysStoppedAnimation(tierColor),
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    'Target: ${fmtMinutes(s.targetTimeMinutes)} · $tierLabel',
                    style: TextStyle(color: Colors.grey.shade700, fontSize: 12),
                    textAlign: TextAlign.center,
                  ),
                ],
              ]),
            ),

            const SizedBox(height: 20),

            // ── Quick-temp chips ──
            if (isLive) ...[
              Text('Quick internal temp', style: Theme.of(context).textTheme.titleSmall),
              const SizedBox(height: 6),
              Wrap(
                spacing: 6,
                runSpacing: 6,
                children: [
                  for (final t in const [120, 130, 140, 145, 155, 160, 165, 175, 195, 203])
                    ActionChip(
                      label: Text('$t°F'),
                      onPressed: () => _setQuickInternal(t),
                    ),
                ],
              ),
              const SizedBox(height: 16),
            ],

            // ── Targets panel ──
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Row(children: [
                      const Text('Targets', style: TextStyle(fontWeight: FontWeight.w700, fontSize: 16)),
                      const Spacer(),
                      if (isLive)
                        TextButton.icon(
                          onPressed: () => setState(() => _editTargets = !_editTargets),
                          icon: Icon(_editTargets ? Icons.check : Icons.edit, size: 16),
                          label: Text(_editTargets ? 'Done' : 'Edit'),
                        ),
                    ]),
                    const SizedBox(height: 4),
                    if (!_editTargets) ...[
                      _kv('Time',            fmtMinutes(s.targetTimeMinutes)),
                      _kv('Surface temp',    fmtTemp(s.targetTempF)),
                      _kv('Internal target', fmtTemp(s.targetInternalF)),
                    ] else ...[
                      Row(children: [
                        Expanded(child: IntField(label: 'Time', controller: _targetTime, suffix: 'min')),
                        const SizedBox(width: 8),
                        Expanded(child: IntField(label: 'Temp', controller: _targetTemp, suffix: '°F')),
                      ]),
                      const SizedBox(height: 8),
                      IntField(label: 'Internal', controller: _targetInternal, suffix: '°F'),
                    ],
                  ],
                ),
              ),
            ),

            const SizedBox(height: 8),

            // ── Actuals panel ──
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    const Text('Actuals (live)', style: TextStyle(fontWeight: FontWeight.w700, fontSize: 16)),
                    const SizedBox(height: 8),
                    Row(children: [
                      Expanded(child: IntField(label: 'Surface', controller: _actualTemp, suffix: '°F')),
                      const SizedBox(width: 8),
                      Expanded(child: IntField(label: 'Internal', controller: _actualInternal, suffix: '°F')),
                    ]),
                    if (s.actualTempF != null && s.targetTempF != null)
                      _delta('Surface', _parseInt(_actualTemp.text), s.targetTempF),
                    if (s.targetInternalF != null && _parseInt(_actualInternal.text) != null)
                      _delta('Internal', _parseInt(_actualInternal.text), s.targetInternalF),
                    const SizedBox(height: 8),
                    LabeledTextField(label: 'Notes', controller: _notes, maxLines: 3,
                      hint: 'Anything you want to remember next time.'),
                  ],
                ),
              ),
            ),

            const SizedBox(height: 24),

            if (isLive)
              FilledButton.icon(
                onPressed: _markDone,
                icon: const Icon(Icons.stop),
                label: const Text('Mark done'),
                style: FilledButton.styleFrom(
                  backgroundColor: const Color(0xffc62828),
                  minimumSize: const Size.fromHeight(56),
                ),
              )
            else
              Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: Colors.green.shade50,
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: Colors.green.shade200),
                ),
                child: Text(
                  'Completed at ${s.endedAt?.toLocal()} — actual time ${fmtMinutes(s.actualTimeMinutes)}.',
                  style: TextStyle(color: Colors.green.shade900),
                ),
              ),
          ],
        ),
      ),
    );
  }

  Widget _kv(String label, String value) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 2),
    child: Row(children: [
      Text(label, style: const TextStyle(color: Colors.grey, fontSize: 13)),
      const Spacer(),
      Text(value, style: const TextStyle(fontWeight: FontWeight.w600)),
    ]),
  );

  Widget _delta(String label, int? actual, int? target) {
    if (actual == null || target == null) return const SizedBox.shrink();
    final d = actual - target;
    if (d == 0) {
      return Padding(
        padding: const EdgeInsets.only(top: 4),
        child: Text('$label: on target.', style: TextStyle(color: Colors.green.shade700, fontSize: 12)),
      );
    }
    final color = d.abs() > 25 ? Colors.red.shade700 : Colors.grey.shade700;
    final sign = d > 0 ? '+' : '';
    return Padding(
      padding: const EdgeInsets.only(top: 4),
      child: Text('$label: $sign$d °F vs target.',
        style: TextStyle(color: color, fontSize: 12)),
    );
  }

  // Forward text-input edits into the debounced save.
  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    // Wire listeners once. Re-adding is idempotent because we remove first.
    for (final c in [_actualTemp, _actualInternal, _notes, _targetTime, _targetTemp, _targetInternal]) {
      c.removeListener(_scheduleSave);
      c.addListener(_scheduleSave);
    }
  }
}

// ── Subwidgets ──────────────────────────────────────────────────────────────

enum _SaveState { idle, saving, saved, error }

class _SaveBadge extends StatelessWidget {
  const _SaveBadge({required this.state, required this.error});
  final _SaveState state;
  final String? error;

  @override
  Widget build(BuildContext context) {
    switch (state) {
      case _SaveState.idle:
        return const SizedBox.shrink();
      case _SaveState.saving:
        return const Padding(
          padding: EdgeInsets.symmetric(horizontal: 12),
          child: Center(child: SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))),
        );
      case _SaveState.saved:
        return const Padding(
          padding: EdgeInsets.symmetric(horizontal: 12),
          child: Center(child: Icon(Icons.cloud_done, color: Colors.green, size: 20)),
        );
      case _SaveState.error:
        return IconButton(
          tooltip: error ?? 'Save failed',
          icon: const Icon(Icons.cloud_off, color: Colors.red),
          onPressed: () {
            ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error ?? 'Save failed')));
          },
        );
    }
  }
}

// ── Post-cook prompt ────────────────────────────────────────────────────────

enum _PostCookChoice { dismiss, saveNew, update }

class _PostCookSheet extends StatelessWidget {
  const _PostCookSheet({required this.session, required this.canUpdate, this.linkedTitle});
  final CookSession session;
  final bool canUpdate;
  final String? linkedTitle;

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.stretch, children: [
          const Text('Save what you learned?', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
          const SizedBox(height: 12),
          Text('You just finished ${session.title} on ${methodLabel(session.method)}.',
            style: const TextStyle(fontSize: 14)),
          const SizedBox(height: 6),
          Text(
            [
              'Time: ${fmtMinutes(session.actualTimeMinutes)}',
              if (session.actualTempF != null) 'Surface: ${session.actualTempF}°F',
              if (session.actualInternalF != null) 'Internal: ${session.actualInternalF}°F',
            ].join(' · '),
            style: const TextStyle(fontSize: 13, color: Colors.grey),
          ),
          if (canUpdate) ...[
            const SizedBox(height: 12),
            Text('Linked card: $linkedTitle',
              style: TextStyle(fontSize: 12, color: Colors.grey.shade700)),
          ],
          const SizedBox(height: 20),
          if (canUpdate)
            OutlinedButton(
              onPressed: () => Navigator.pop(context, _PostCookChoice.update),
              child: const Text('Update my card'),
            ),
          if (canUpdate) const SizedBox(height: 8),
          FilledButton(
            onPressed: () => Navigator.pop(context, _PostCookChoice.saveNew),
            child: const Text('Save as new card'),
          ),
          const SizedBox(height: 8),
          TextButton(
            onPressed: () => Navigator.pop(context, _PostCookChoice.dismiss),
            child: const Text('No thanks'),
          ),
        ]),
      ),
    );
  }
}
